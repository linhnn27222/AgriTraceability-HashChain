using AgriTraceability.Application.Common;
using AgriTraceability.Application.DTOs;

namespace AgriTraceability.Application.Interfaces;

public interface ILateEventService
{
    Task<OperationResult<LateEventRequestResponse>> SubmitAsync(
        long userId,
        long batchId,
        CreateLateEventRequest request,
        string? idempotencyKey,
        CancellationToken cancellationToken);

    Task<OperationResult<LateEventDecisionResponse>> ApproveOrRejectAsync(
        long adminUserId,
        long requestId,
        LateEventApprovalRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken);
}
