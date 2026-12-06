namespace AgriTraceability.Application.Interfaces;

using AgriTraceability.Application.Common;
using AgriTraceability.Application.DTOs;

public interface IBatchService
{
    Task<OperationResult<CatalogPage<BatchDto>>> GetBatchesAsync(
        long userId,
        BatchListQuery query,
        CancellationToken cancellationToken);

    Task<OperationResult<BatchDto>> GetBatchAsync(
        long userId,
        long batchId,
        CancellationToken cancellationToken);

    Task<OperationResult<CatalogPage<SupplyChainEventDto>>> GetBatchEventsAsync(
        long userId,
        long batchId,
        BatchEventListQuery query,
        CancellationToken cancellationToken);
}
