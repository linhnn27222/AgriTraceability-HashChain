using AgriTraceability.Application.Common;
using AgriTraceability.Application.DTOs;

namespace AgriTraceability.Application.Interfaces;

public interface IBatchWriteService
{
    Task<OperationResult<BatchCreationResponse>> CreateBatchAsync(
        long userId,
        CreateBatchRequest request,
        CancellationToken cancellationToken);

    Task<OperationResult<BatchQrOperationResult>> CreateOrGetQrAsync(
        long userId,
        long batchId,
        CancellationToken cancellationToken);
}
