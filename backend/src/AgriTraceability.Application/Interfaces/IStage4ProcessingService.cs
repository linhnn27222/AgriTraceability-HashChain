using AgriTraceability.Application.Common;
using AgriTraceability.Application.DTOs;

namespace AgriTraceability.Application.Interfaces;

public interface IStage4ProcessingService
{
    Task<OperationResult<QualityInspectionResponse>> CreateQualityInspectionAsync(
        long actorId,
        long batchId,
        CreateQualityInspectionRequest request,
        string? idempotencyKey,
        CancellationToken cancellationToken);
}
