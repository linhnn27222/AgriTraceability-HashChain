using AgriTraceability.Application.Common;
using AgriTraceability.Application.DTOs;

namespace AgriTraceability.Application.Interfaces;

public interface IShipmentService
{
    Task<OperationResult<ShipmentResponse>> CreateShipmentAsync(
        long actorId,
        CreateShipmentRequest request,
        CancellationToken cancellationToken);

    Task<OperationResult<TransportedEventResponse>> CreateTransportedEventAsync(
        long actorId,
        long shipmentId,
        long batchId,
        CreateTransportedEventRequest request,
        string? idempotencyKey,
        CancellationToken cancellationToken);
}
