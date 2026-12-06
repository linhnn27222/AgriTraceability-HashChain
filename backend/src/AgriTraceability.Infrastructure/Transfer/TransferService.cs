using System.Data;
using System.Globalization;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using AgriTraceability.Application.Common;
using AgriTraceability.Application.DTOs;
using AgriTraceability.Application.Interfaces;
using AgriTraceability.Domain.Entities;
using AgriTraceability.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace AgriTraceability.Infrastructure.Transfer;

public sealed class TransferService(
    ApplicationDbContext context,
    IAccessControlService accessControlService,
    IHashChainService hashChainService) : ITransferService
{
    public async Task<OperationResult<TransferCreationResponse>> CreateTransferAsync(
        long actorId,
        CreateTransferRequest request,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey) ||
            string.IsNullOrWhiteSpace(request.ReceiverOrganizationId) ||
            request.Lines.Count == 0 ||
            request.TransferTime.UtcDateTime.Ticks % TimeSpan.TicksPerMillisecond != 0)
            return new(OperationStatus.InvalidInput, null);
        if (!long.TryParse(request.ReceiverOrganizationId, NumberStyles.None, CultureInfo.InvariantCulture, out var receiverId) ||
            receiverId <= 0)
            return new(OperationStatus.InvalidInput, null);

        await using var transaction = await context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var receiver = await context.Organizations.AsNoTracking()
            .SingleOrDefaultAsync(item => item.OrganizationId == receiverId && item.Status == "ACTIVE",
                cancellationToken);
        if (receiver is null)
            return new(OperationStatus.NotFound, null);

        var now = DateTimeOffset.FromUnixTimeMilliseconds(
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        var parsedLines = new List<(long BatchId, decimal Quantity, string Canonical, short UnitId)>();
        long? senderId = null;
        var batchIds = new HashSet<long>();

        foreach (var line in request.Lines)
        {
            if (!long.TryParse(line.BatchId, NumberStyles.None, CultureInfo.InvariantCulture, out var batchId) ||
                batchId <= 0 ||
                !batchIds.Add(batchId))
                return new(OperationStatus.InvalidInput, null);

            var batch = await context.Batches
                .FromSqlInterpolated($"SELECT TOP(1) * FROM [Batch] WITH (UPDLOCK,HOLDLOCK) WHERE [BatchId]={batchId}")
                .SingleOrDefaultAsync(cancellationToken);
            if (batch is null)
                return new(OperationStatus.NotFound, null);
            if (batch.UnitId != line.UnitId)
                return new(OperationStatus.InvalidInput, null);

            senderId ??= batch.OrganizationId;
            if (batch.OrganizationId != senderId.Value ||
                senderId.Value == receiverId)
                return new(OperationStatus.InvalidInput, null);

            var unit = await context.UnitsOfMeasure.AsNoTracking()
                .SingleOrDefaultAsync(item => item.UnitId == line.UnitId && item.DecimalPrecision <= 3,
                    cancellationToken);
            if (unit is null ||
                !TryParseQuantity(line.TransferredQuantity, unit.DecimalPrecision, out var quantity, out var canonical))
                return new(OperationStatus.InvalidInput, null);

            parsedLines.Add((batchId, quantity, canonical, line.UnitId));
        }

        if (senderId is null)
            return new(OperationStatus.InvalidInput, null);
        if (!await accessControlService.HasOrganizationPermissionAsync(
                actorId,
                senderId.Value,
                "batch.event.create",
                cancellationToken))
            return new(OperationStatus.Forbidden, null);

        var idemResult = await ApplyIdempotencyAsync(
            "TRANSFER_CREATE_V1",
            actorId,
            senderId.Value,
            idempotencyKey,
            JsonSerializer.Serialize(request),
            cancellationToken);
        if (idemResult.Status == OperationStatus.Success &&
            idemResult.Replay is TransferCreationResponse replay)
        {
            await transaction.CommitAsync(cancellationToken);
            return new(OperationStatus.Success, replay);
        }
        if (idemResult.Status != OperationStatus.Success)
            return new(idemResult.Status, null);

        var transfer = new TransferRequest
        {
            SenderOrganizationId = senderId.Value,
            ReceiverOrganizationId = receiverId,
            CreatedBy = actorId,
            TransferTime = request.TransferTime.UtcDateTime,
            LocationText = request.Location,
            Note = request.Note,
            CreatedAt = now.UtcDateTime
        };
        context.TransferRequests.Add(transfer);
        await context.SaveChangesAsync(cancellationToken);

        var responses = new List<TransferLineResponse>();
        foreach (var line in parsedLines)
        {
            var batch = await context.Batches
                .AsNoTracking()
                .SingleAsync(item => item.BatchId == line.BatchId, cancellationToken);

            var custody = await context.BatchCustodyBalances
                .FromSqlInterpolated(
                    $"SELECT TOP(1) * FROM [BatchCustodyBalance] WITH (UPDLOCK,HOLDLOCK) WHERE [BatchId]={line.BatchId} AND [OrganizationId]={senderId.Value}")
                .SingleOrDefaultAsync(cancellationToken);
            if (custody is null)
            {
                custody = new BatchCustodyBalance
                {
                    BatchId = line.BatchId,
                    OrganizationId = senderId.Value,
                    Quantity = batch.InitialQuantity,
                    ReservedQuantity = 0m,
                    InProcessQuantity = 0m,
                    UnitId = line.UnitId,
                    UpdatedAt = now.UtcDateTime
                };
                context.BatchCustodyBalances.Add(custody);
                await context.SaveChangesAsync(cancellationToken);
            }

            var available = custody.Quantity - custody.ReservedQuantity - custody.InProcessQuantity;
            if (available < line.Quantity)
                return new(OperationStatus.Conflict, null);

            var lineId = await GetNextIdentityAsync(
                "TransferLine",
                "TransferLineId",
                cancellationToken);
            var append = await hashChainService.AppendAsync(
                new AppendEventRequest(
                    line.BatchId,
                    actorId,
                    senderId.Value,
                    "TRANSFER_CREATED",
                    new DateTimeOffset(now.UtcDateTime, TimeSpan.Zero),
                    JsonSerializer.SerializeToElement(new
                    {
                        TransferRequestId = transfer.TransferRequestId.ToString(CultureInfo.InvariantCulture),
                        TransferLineId = lineId.ToString(CultureInfo.InvariantCulture),
                        ReceiverOrganizationId = receiverId.ToString(CultureInfo.InvariantCulture),
                        TransferredQuantity = line.Canonical,
                        UnitId = line.UnitId
                    }),
                    "1.0"),
                cancellationToken);

            await InsertTransferLineAsync(
                lineId,
                transfer.TransferRequestId,
                line.BatchId,
                line.Quantity,
                line.UnitId,
                now.UtcDateTime,
                append.EventId,
                cancellationToken);

            var reservation = new TransferReservation
            {
                TransferLineId = lineId,
                BatchId = line.BatchId,
                SenderOrganizationId = senderId.Value,
                ReservedQuantity = line.Quantity,
                RemainingReservedQuantity = line.Quantity,
                CreatedAt = now.UtcDateTime,
                ExpiresAt = now.UtcDateTime.AddHours(24),
                Status = "ACTIVE"
            };
            context.TransferReservations.Add(reservation);

            custody.ReservedQuantity += line.Quantity;
            custody.UpdatedAt = now.UtcDateTime;

            responses.Add(new TransferLineResponse(
                lineId.ToString(CultureInfo.InvariantCulture),
                line.BatchId.ToString(CultureInfo.InvariantCulture),
                line.Canonical,
                line.UnitId,
                "PENDING",
                append.EventId.ToString(CultureInfo.InvariantCulture)));
        }

        context.AuditLogs.Add(new AuditLog
        {
            UserId = actorId,
            OrganizationId = senderId.Value,
            ActionCode = "TRANSFER_CREATED",
            EntityName = "TransferRequest",
            EntityId = transfer.TransferRequestId.ToString(CultureInfo.InvariantCulture),
            ActionTime = now.UtcDateTime,
            Details = $"ReceiverOrganizationId={receiverId};LineCount={parsedLines.Count}"
        });
        await context.SaveChangesAsync(cancellationToken);

        var response = new TransferCreationResponse(
            transfer.TransferRequestId.ToString(CultureInfo.InvariantCulture),
            senderId.Value.ToString(CultureInfo.InvariantCulture),
            receiverId.ToString(CultureInfo.InvariantCulture),
            new DateTimeOffset(transfer.TransferTime, TimeSpan.Zero),
            responses);

        await CompleteIdempotencyAsync(
            "TRANSFER_CREATE_V1",
            actorId,
            senderId.Value,
            idempotencyKey,
            response,
            cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(OperationStatus.Success, response);
    }

    public async Task<OperationResult<TransferReceiptResponse>> CreateReceiptAsync(
        long actorId,
        long transferRequestId,
        long transferLineId,
        CreateTransferReceiptRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey) ||
            transferRequestId <= 0 ||
            transferLineId <= 0 ||
            request.UnitId <= 0 ||
            request.EventTime.UtcDateTime.Ticks % TimeSpan.TicksPerMillisecond != 0)
            return new(OperationStatus.InvalidInput, null);
        if (!TryParseNonnegative(request.AcceptedQuantity, out var accepted) ||
            !TryParseNonnegative(request.RejectedQuantity, out var rejected) ||
            accepted == 0m && rejected == 0m)
            return new(OperationStatus.InvalidInput, null);

        await using var transaction = await context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var line = await context.TransferLines
            .FromSqlInterpolated(
                $"SELECT TOP(1) * FROM [TransferLine] WITH (UPDLOCK,HOLDLOCK) WHERE [TransferLineId]={transferLineId}")
            .SingleOrDefaultAsync(cancellationToken);
        if (line is null)
            return new(OperationStatus.NotFound, null);
        var transfer = await context.TransferRequests.AsNoTracking()
            .SingleOrDefaultAsync(item => item.TransferRequestId == transferRequestId,
                cancellationToken);
        if (transfer is null ||
            line.TransferRequestId != transferRequestId)
            return new(OperationStatus.Conflict, null);

        if (!await accessControlService.HasOrganizationPermissionAsync(
                actorId,
                transfer.ReceiverOrganizationId,
                "batch.event.create",
                cancellationToken))
            return new(OperationStatus.Forbidden, null);

        var unit = await context.UnitsOfMeasure.AsNoTracking()
            .SingleOrDefaultAsync(item => item.UnitId == line.UnitId && item.DecimalPrecision <= 3,
                cancellationToken);
        if (unit is null ||
            line.UnitId != request.UnitId)
            return new(OperationStatus.InvalidInput, null);

        // Reparse quantities against the line Unit decimal precision.
        if (!TryParseQuantity(request.AcceptedQuantity, unit.DecimalPrecision, out accepted, out var acceptedCanonical) ||
            !TryParseQuantity(request.RejectedQuantity, unit.DecimalPrecision, out rejected, out var rejectedCanonical))
            return new(OperationStatus.InvalidInput, null);
        if (accepted == 0m && rejected == 0m)
            return new(OperationStatus.InvalidInput, null);
        if (rejected > 0m && string.IsNullOrWhiteSpace(request.Reason))
            return new(OperationStatus.InvalidInput, null);

        var idem = await ApplyIdempotencyAsync(
            "RECEIPT_CREATE_V1",
            actorId,
            transfer.ReceiverOrganizationId,
            idempotencyKey,
            JsonSerializer.Serialize(request),
            cancellationToken);
        if (idem.Status == OperationStatus.Success &&
            idem.Replay is TransferReceiptResponse receiptReplay)
        {
            await transaction.CommitAsync(cancellationToken);
            return new(OperationStatus.Success, receiptReplay);
        }
        if (idem.Status != OperationStatus.Success)
            return new(idem.Status, null);

        if (line.Status == "CONFIRMED" ||
            line.Status == "REJECTED" ||
            line.Status == "EXPIRED")
            return new(OperationStatus.Conflict, null);

        var reservation = await context.TransferReservations
            .FromSqlInterpolated(
                $"SELECT TOP(1) * FROM [TransferReservation] WITH (UPDLOCK,HOLDLOCK) WHERE [TransferLineId]={transferLineId} AND [BatchId]={line.BatchId}")
            .SingleOrDefaultAsync(cancellationToken);
        if (reservation is null)
            return new(OperationStatus.NotFound, null);

        var now = DateTimeOffset.FromUnixTimeMilliseconds(
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        if (reservation.Status != "ACTIVE" ||
            reservation.ExpiresAt <= now.UtcDateTime)
        {
            await ExpireReservationAsync(
                reservation,
                line,
                actorId,
                transfer.ReceiverOrganizationId,
                now.UtcDateTime,
                cancellationToken);
            return new(OperationStatus.Conflict, null);
        }

        var receipts = await context.TransferReceipts.AsNoTracking()
            .Where(item => item.TransferLineId == transferLineId)
            .ToListAsync(cancellationToken);
        var acceptedTotal = receipts.Sum(item => item.AcceptedQuantity) + accepted;
        var rejectedTotal = receipts.Sum(item => item.RejectedQuantity) + rejected;
        if (acceptedTotal + rejectedTotal > line.TransferredQuantity)
            return new(OperationStatus.Conflict, null);

        var consumption = accepted + rejected;
        if (consumption > reservation.RemainingReservedQuantity)
            return new(OperationStatus.Conflict, null);

        var receiptId = await GetNextIdentityAsync(
            "TransferReceipt",
            "TransferReceiptId",
            cancellationToken);

        var receivedPayload = new Dictionary<string, object>
        {
            ["TransferRequestId"] = transferRequestId.ToString(CultureInfo.InvariantCulture),
            ["TransferLineId"] = transferLineId.ToString(CultureInfo.InvariantCulture),
            ["TransferReceiptId"] = receiptId.ToString(CultureInfo.InvariantCulture),
            ["AcceptedQuantity"] = acceptedCanonical,
            ["RejectedQuantity"] = rejectedCanonical,
            ["UnitId"] = line.UnitId
        };
        if (rejected > 0m)
        {
            receivedPayload["Reason"] = request.Reason!;
        }

        var received = await hashChainService.AppendAsync(
            new AppendEventRequest(
                line.BatchId,
                actorId,
                transfer.ReceiverOrganizationId,
                "RECEIVED",
                new DateTimeOffset(request.EventTime.UtcDateTime, TimeSpan.Zero),
                JsonSerializer.SerializeToElement(receivedPayload),
                "1.0"),
            cancellationToken);

        await InsertTransferReceiptAsync(
            receiptId,
            transferLineId,
            reservation.TransferReservationId,
            line.BatchId,
            accepted,
            rejected,
            line.UnitId,
            request.Reason,
            actorId,
            request.EventTime.UtcDateTime,
            received.EventId,
            cancellationToken);

        var senderCustody = await context.BatchCustodyBalances
            .FromSqlInterpolated(
                $"SELECT TOP(1) * FROM [BatchCustodyBalance] WITH (UPDLOCK,HOLDLOCK) WHERE [BatchId]={line.BatchId} AND [OrganizationId]={transfer.SenderOrganizationId}")
            .SingleOrDefaultAsync(cancellationToken);
        if (senderCustody is null)
            return new(OperationStatus.InvalidInput, null);

        senderCustody.ReservedQuantity -= consumption;
        if (senderCustody.ReservedQuantity < 0m)
            return new(OperationStatus.Conflict, null);
        if (accepted > 0m)
            senderCustody.Quantity -= accepted;
        senderCustody.UpdatedAt = now.UtcDateTime;

        var receiverCustody = await context.BatchCustodyBalances
            .FromSqlInterpolated(
                $"SELECT TOP(1) * FROM [BatchCustodyBalance] WITH (UPDLOCK,HOLDLOCK) WHERE [BatchId]={line.BatchId} AND [OrganizationId]={transfer.ReceiverOrganizationId}")
            .SingleOrDefaultAsync(cancellationToken);
        if (receiverCustody is null)
        {
            receiverCustody = new BatchCustodyBalance
            {
                BatchId = line.BatchId,
                OrganizationId = transfer.ReceiverOrganizationId,
                Quantity = accepted,
                ReservedQuantity = 0m,
                InProcessQuantity = 0m,
                UnitId = line.UnitId,
                UpdatedAt = now.UtcDateTime
            };
            context.BatchCustodyBalances.Add(receiverCustody);
        }
        else
        {
            receiverCustody.Quantity += accepted;
            receiverCustody.UpdatedAt = now.UtcDateTime;
        }

        reservation.RemainingReservedQuantity -= consumption;
        reservation.UpdatedBy = actorId;
        reservation.FinalizedAt = reservation.RemainingReservedQuantity == 0m
            ? now.UtcDateTime
            : null;
        reservation.Status = reservation.RemainingReservedQuantity == 0m
            ? "SETTLED"
            : "ACTIVE";

        string? confirmationEventId = null;
        if (acceptedTotal == line.TransferredQuantity)
        {
            line.Status = "CONFIRMED";
            var confirmation = await hashChainService.AppendAsync(
                new AppendEventRequest(
                    line.BatchId,
                    actorId,
                    transfer.ReceiverOrganizationId,
                    "TRANSFER_CONFIRMED",
                    new DateTimeOffset(request.EventTime.UtcDateTime, TimeSpan.Zero),
                    JsonSerializer.SerializeToElement(new
                    {
                        TransferRequestId = transferRequestId.ToString(CultureInfo.InvariantCulture),
                        TransferLineId = transferLineId.ToString(CultureInfo.InvariantCulture),
                        TransferredQuantity = line.TransferredQuantity.ToString("0.000", CultureInfo.InvariantCulture),
                        UnitId = line.UnitId
                    }),
                    "1.0"),
                cancellationToken);
            line.TransferConfirmedEventId = confirmation.EventId;
            confirmationEventId = confirmation.EventId.ToString(CultureInfo.InvariantCulture);
            context.AuditLogs.Add(new AuditLog
            {
                UserId = actorId,
                OrganizationId = transfer.ReceiverOrganizationId,
                ActionCode = "TRANSFER_CONFIRMED",
                EntityName = "TransferLine",
                EntityId = transferLineId.ToString(CultureInfo.InvariantCulture),
                ActionTime = now.UtcDateTime,
                Details = $"EventId={confirmation.EventId};AcceptedTotal={acceptedTotal.ToString("0.000", CultureInfo.InvariantCulture)}"
            });
        }
        else if (acceptedTotal + rejectedTotal == line.TransferredQuantity)
        {
            line.Status = "REJECTED";
        }
        else
        {
            line.Status = "PARTIALLY_CONFIRMED";
        }

        var remaining = line.TransferredQuantity - acceptedTotal - rejectedTotal;
        var response = new TransferReceiptResponse(
            receiptId.ToString(CultureInfo.InvariantCulture),
            transferRequestId.ToString(CultureInfo.InvariantCulture),
            transferLineId.ToString(CultureInfo.InvariantCulture),
            line.BatchId.ToString(CultureInfo.InvariantCulture),
            acceptedCanonical,
            rejectedCanonical,
            acceptedTotal.ToString("0.000", CultureInfo.InvariantCulture),
            rejectedTotal.ToString("0.000", CultureInfo.InvariantCulture),
            remaining.ToString("0.000", CultureInfo.InvariantCulture),
            line.UnitId,
            line.Status,
            received.EventId.ToString(CultureInfo.InvariantCulture),
            confirmationEventId);

        context.AuditLogs.Add(new AuditLog
        {
            UserId = actorId,
            OrganizationId = transfer.ReceiverOrganizationId,
            ActionCode = "TRANSFER_RECEIPT_RECORDED",
            EntityName = "TransferReceipt",
            EntityId = receiptId.ToString(CultureInfo.InvariantCulture),
            ActionTime = now.UtcDateTime,
            Details = $"LineId={transferLineId};Accepted={acceptedCanonical};Rejected={rejectedCanonical}"
        });
        await context.SaveChangesAsync(cancellationToken);
        await CompleteIdempotencyAsync(
            "RECEIPT_CREATE_V1",
            actorId,
            transfer.ReceiverOrganizationId,
            idempotencyKey,
            response,
            cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(OperationStatus.Success, response);
    }

    private async Task<long> GetNextIdentityAsync(
        string tableName,
        string identityColumn,
        CancellationToken cancellationToken)
    {
        var connection = context.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT COALESCE(MAX([{identityColumn}]),0)+1 FROM [dbo].[{tableName}] WITH (UPDLOCK,HOLDLOCK)";
        command.Transaction = context.Database.CurrentTransaction?.GetDbTransaction();
        return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
    }

    private async Task InsertTransferLineAsync(
        long lineId,
        long transferId,
        long batchId,
        decimal quantity,
        short unitId,
        DateTime createdAt,
        long createdEventId,
        CancellationToken cancellationToken)
    {
        await context.Database.ExecuteSqlRawAsync(
            "SET IDENTITY_INSERT [dbo].[TransferLine] ON;",
            cancellationToken);
        try
        {
            await context.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO [dbo].[TransferLine]
                    ([TransferLineId],[TransferRequestId],[BatchId],[TransferredQuantity],[UnitId],[Status],[ExpiresAt],[TransferCreatedEventId],[TransferConfirmedEventId])
                VALUES ({0},{1},{2},{3},{4},'PENDING',{5},{6},NULL);
                """,
                parameters:
                [
                    lineId, transferId, batchId, quantity, unitId,
                    createdAt.AddDays(7), createdEventId
                ],
                cancellationToken);
        }
        finally
        {
            await context.Database.ExecuteSqlRawAsync(
                "SET IDENTITY_INSERT [dbo].[TransferLine] OFF;",
                cancellationToken);
        }
    }

    private async Task InsertTransferReceiptAsync(
        long receiptId,
        long lineId,
        long reservationId,
        long batchId,
        decimal accepted,
        decimal rejected,
        short unitId,
        string? reason,
        long recordedBy,
        DateTime recordedAt,
        long eventId,
        CancellationToken cancellationToken)
    {
        await context.Database.ExecuteSqlRawAsync(
            "SET IDENTITY_INSERT [dbo].[TransferReceipt] ON;",
            cancellationToken);
        try
        {
            await context.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO [dbo].[TransferReceipt]
                    ([TransferReceiptId],[TransferLineId],[TransferReservationId],[BatchId],[AcceptedQuantity],[RejectedQuantity],[UnitId],[Reason],[RecordedBy],[RecordedAt],[EventId])
                VALUES ({0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10});
                """,
                parameters:
                [
                    receiptId, lineId, reservationId, batchId, accepted, rejected,
                    unitId, reason as object ?? (object)null!, recordedBy, recordedAt, eventId
                ],
                cancellationToken);
        }
        finally
        {
            await context.Database.ExecuteSqlRawAsync(
                "SET IDENTITY_INSERT [dbo].[TransferReceipt] OFF;",
                cancellationToken);
        }
    }

    private async Task ExpireReservationAsync(
        TransferReservation reservation,
        TransferLine line,
        long actorId,
        long receiverOrganizationId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var senderCustody = await context.BatchCustodyBalances
            .FromSqlInterpolated(
                $"SELECT TOP(1) * FROM [BatchCustodyBalance] WITH (UPDLOCK,HOLDLOCK) WHERE [BatchId]={line.BatchId} AND [OrganizationId]={reservation.SenderOrganizationId}")
            .SingleAsync(cancellationToken);
        senderCustody.ReservedQuantity -= reservation.RemainingReservedQuantity;
        if (senderCustody.ReservedQuantity < 0m)
            throw new InvalidOperationException("Custody reserved quantity invariant violated.");
        senderCustody.UpdatedAt = now;
        reservation.Status = "EXPIRED";
        reservation.RemainingReservedQuantity = 0m;
        reservation.FinalizedAt = now;
        reservation.FinalizationReason = "Reservation expired after 24 hours.";
        reservation.UpdatedBy = actorId;
        line.Status = "EXPIRED";
        context.AuditLogs.Add(new AuditLog
        {
            UserId = actorId,
            OrganizationId = receiverOrganizationId,
            ActionCode = "TRANSFER_RESERVATION_EXPIRED",
            EntityName = "TransferReservation",
            EntityId = reservation.TransferReservationId.ToString(CultureInfo.InvariantCulture),
            ActionTime = now,
            Details = "Expired reservation was released without custody transfer."
        });
        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task<(OperationStatus Status, object? Replay)> ApplyIdempotencyAsync(
        string scope,
        long actorId,
        long organizationId,
        string key,
        string requestJson,
        CancellationToken cancellationToken)
    {
        var fingerprint = Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(requestJson)))
            .ToLowerInvariant();
        var existing = await context.IdempotencyRecords
            .SingleOrDefaultAsync(item =>
                item.ActorId == actorId &&
                item.OrganizationId == organizationId &&
                item.OperationScope == scope &&
                item.IdempotencyKey == key,
                cancellationToken);
        if (existing is not null)
        {
            if (existing.RequestFingerprint != fingerprint)
                return (OperationStatus.Conflict, null);
            if (existing.Status == "IN_PROGRESS")
                return (OperationStatus.Conflict, null);
            if (existing.Status == "COMPLETED" &&
                existing.ResponseBody is not null)
            {
                if (scope == "TRANSFER_CREATE_V1")
                {
                    return (OperationStatus.Success,
                        JsonSerializer.Deserialize<TransferCreationResponse>(existing.ResponseBody));
                }
                if (scope == "RECEIPT_CREATE_V1")
                {
                    return (OperationStatus.Success,
                        JsonSerializer.Deserialize<TransferReceiptResponse>(existing.ResponseBody));
                }
                return (OperationStatus.Success, null);
            }
            return (OperationStatus.Conflict, null);
        }

        context.IdempotencyRecords.Add(new IdempotencyRecord
        {
            ActorId = actorId,
            OrganizationId = organizationId,
            OperationScope = scope,
            IdempotencyKey = key,
            RequestFingerprint = fingerprint,
            Status = "IN_PROGRESS",
            CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync(cancellationToken);
        return (OperationStatus.Success, null);
    }

    private async Task CompleteIdempotencyAsync(
        string scope,
        long actorId,
        long organizationId,
        string key,
        object response,
        CancellationToken cancellationToken)
    {
        var record = await context.IdempotencyRecords
            .SingleAsync(item =>
                item.ActorId == actorId &&
                item.OrganizationId == organizationId &&
                item.OperationScope == scope &&
                item.IdempotencyKey == key,
                cancellationToken);
        record.Status = "COMPLETED";
        record.ResponseStatusCode = 201;
        record.ResponseBody = JsonSerializer.Serialize(response);
        record.FinalizedAt = DateTime.UtcNow;
        record.ExpiresAt = DateTime.UtcNow.AddDays(30);
        await context.SaveChangesAsync(cancellationToken);
    }

    private static bool TryParseQuantity(
        string text,
        byte decimalPrecision,
        out decimal value,
        out string canonical)
    {
        value = 0m;
        canonical = string.Empty;
        if (string.IsNullOrWhiteSpace(text) || text != text.Trim())
            return false;
        if (!decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value))
            return false;
        if (value < 0m || value > 999999999999999m)
            return false;
        var dot = text.IndexOf('.');
        var fraction = dot >= 0 ? text[(dot + 1)..].TrimEnd('0') : string.Empty;
        if (fraction.Length > decimalPrecision)
            return false;
        canonical = value.ToString("0.000", CultureInfo.InvariantCulture);
        return true;
    }

    private static bool TryParseNonnegative(string text, out decimal value)
    {
        return decimal.TryParse(
                   text,
                   NumberStyles.AllowDecimalPoint,
                   CultureInfo.InvariantCulture,
                   out value) &&
               value >= 0m;
    }
}
