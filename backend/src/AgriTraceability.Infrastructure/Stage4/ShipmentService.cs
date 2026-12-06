using System.Globalization;
using System.Data;
using System.Text.Json;
using AgriTraceability.Application.Common;
using AgriTraceability.Application.DTOs;
using AgriTraceability.Application.Interfaces;
using AgriTraceability.Domain.Entities;
using AgriTraceability.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace AgriTraceability.Infrastructure.Stage4;

public sealed class ShipmentService(
    ApplicationDbContext context,
    IAccessControlService accessControlService,
    IHashChainService hashChainService) : IShipmentService
{
    public async Task<OperationResult<ShipmentResponse>> CreateShipmentAsync(
        long actorId,
        CreateShipmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!long.TryParse(request.CarrierOrganizationId, NumberStyles.None, CultureInfo.InvariantCulture, out var carrierId) ||
            carrierId <= 0)
            return new(OperationStatus.InvalidInput, null);
        if (!await accessControlService.HasOrganizationPermissionAsync(
                actorId,
                carrierId,
                "batch.event.create",
                cancellationToken))
            return new(OperationStatus.Forbidden, null);

        await using var transaction = await context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);
        var now = DateTimeOffset.FromUnixTimeMilliseconds(
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()).UtcDateTime;
        var shipment = new Shipment
        {
            ShipmentCode = request.ShipmentCode,
            CarrierOrganizationId = carrierId,
            OriginLocation = request.OriginLocation,
            DestinationLocation = request.DestinationLocation,
            Status = "PLANNED",
            CreatedBy = actorId
        };
        context.Shipments.Add(shipment);
        await context.SaveChangesAsync(cancellationToken);

        foreach (var item in request.Batches)
        {
            if (!long.TryParse(item.BatchId, NumberStyles.None, CultureInfo.InvariantCulture, out var batchId) ||
                batchId <= 0 ||
                !decimal.TryParse(item.Quantity, System.Globalization.NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture, out var quantity) ||
                quantity < 0m)
                return new(OperationStatus.InvalidInput, null);
            var batch = await context.Batches.SingleOrDefaultAsync(
                row => row.BatchId == batchId,
                cancellationToken);
            if (batch is null)
                return new(OperationStatus.NotFound, null);
            if (batch.OrganizationId != carrierId || batch.UnitId != item.UnitId)
                return new(OperationStatus.InvalidInput, null);

            context.ShipmentBatches.Add(new ShipmentBatch
            {
                ShipmentId = shipment.ShipmentId,
                BatchId = batchId,
                Quantity = quantity,
                UnitId = item.UnitId
            });
        }
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(
            OperationStatus.Success,
            new ShipmentResponse(
                shipment.ShipmentId.ToString(CultureInfo.InvariantCulture),
                shipment.ShipmentCode,
                shipment.Status));
    }

    public async Task<OperationResult<TransportedEventResponse>> CreateTransportedEventAsync(
        long actorId,
        long shipmentId,
        long batchId,
        CreateTransportedEventRequest request,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var shipment = await context.Shipments.AsNoTracking()
            .SingleOrDefaultAsync(item => item.ShipmentId == shipmentId, cancellationToken);
        if (shipment is null)
            return new(OperationStatus.NotFound, null);
        var linkedBatch = await context.ShipmentBatches.AsNoTracking()
            .SingleOrDefaultAsync(item =>
                item.ShipmentId == shipmentId && item.BatchId == batchId,
                cancellationToken);
        if (linkedBatch is null)
            return new(OperationStatus.NotFound, null);
        var batch = await context.Batches.AsNoTracking()
            .SingleAsync(item => item.BatchId == batchId, cancellationToken);
        if (!await accessControlService.HasOrganizationPermissionAsync(
                actorId,
                batch.OrganizationId,
                "batch.event.create",
                cancellationToken))
            return new(OperationStatus.Forbidden, null);

        await using var transaction = await context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);
        var shipmentEvent = new ShipmentEvent
        {
            ShipmentId = shipmentId,
            EventType = request.ShipmentEventType,
            EventTime = request.EventTime.UtcDateTime,
            RecordedBy = actorId,
            TemperatureC = request.TemperatureC,
            HumidityPercent = request.HumidityPercent,
            Note = request.Note
        };
        context.ShipmentEvents.Add(shipmentEvent);
        await context.SaveChangesAsync(cancellationToken);

        var append = await hashChainService.AppendAsync(
            new AppendEventRequest(
                batchId,
                actorId,
                batch.OrganizationId,
                "TRANSPORTED",
                request.EventTime,
                JsonSerializer.SerializeToElement(new
                {
                    ShipmentId = shipmentId.ToString(CultureInfo.InvariantCulture),
                    ShipmentEventId = shipmentEvent.ShipmentEventId.ToString(CultureInfo.InvariantCulture),
                    ShipmentEventType = request.ShipmentEventType,
                    TemperatureC = request.TemperatureC.HasValue
                        ? request.TemperatureC.Value.ToString("0.00", CultureInfo.InvariantCulture)
                        : null,
                    HumidityPercent = request.HumidityPercent.HasValue
                        ? request.HumidityPercent.Value.ToString("0.00", CultureInfo.InvariantCulture)
                        : null,
                    Note = request.Note
                }),
                "1.0",
                idempotencyKey),
            cancellationToken);
        shipmentEvent.TraceabilityEventId = append.EventId;
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new(
            OperationStatus.Success,
            new TransportedEventResponse(
                shipmentEvent.ShipmentEventId.ToString(CultureInfo.InvariantCulture),
                append.EventId.ToString(CultureInfo.InvariantCulture),
                append.ChainSequence.ToString(CultureInfo.InvariantCulture)));
    }
}
