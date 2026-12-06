using AgriTraceability.Application.Common;
using AgriTraceability.Application.DTOs;

namespace AgriTraceability.Application.Interfaces;

public interface ITransferService
{
    Task<OperationResult<TransferCreationResponse>> CreateTransferAsync(
        long actorId,
        CreateTransferRequest request,
        string? idempotencyKey,
        CancellationToken cancellationToken);

    Task<OperationResult<TransferReceiptResponse>> CreateReceiptAsync(
        long actorId,
        long transferRequestId,
        long transferLineId,
        CreateTransferReceiptRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken);
}
