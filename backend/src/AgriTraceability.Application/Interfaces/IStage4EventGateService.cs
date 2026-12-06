using AgriTraceability.Application.Common;
using AgriTraceability.Application.DTOs;

namespace AgriTraceability.Application.Interfaces;

public interface IStage4EventGateService
{
    Task<OperationResult<object>> RejectUnapprovedEventTypeAsync(
        long batchId,
        long userId,
        CreateBusinessEventRequest request,
        string? idempotencyKey,
        CancellationToken cancellationToken);

    OperationResult<object> RejectUnapprovedLateEvent(
        long batchId,
        long userId,
        CreateLateEventRequest request);
}
