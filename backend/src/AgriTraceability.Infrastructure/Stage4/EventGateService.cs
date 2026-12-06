using AgriTraceability.Application.Common;
using AgriTraceability.Application.DTOs;
using AgriTraceability.Application.Interfaces;
using AgriTraceability.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace AgriTraceability.Infrastructure.Stage4;

public sealed class EventGateService(
    ApplicationDbContext context,
    IAccessControlService accessControlService) : IStage4EventGateService
{
    public async Task<OperationResult<object>> RejectUnapprovedEventTypeAsync(
        long batchId,
        long userId,
        CreateBusinessEventRequest request,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var organizationId = await context.Batches.AsNoTracking()
            .Where(item => item.BatchId == batchId)
            .Select(item => (long?)item.OrganizationId)
            .SingleOrDefaultAsync(cancellationToken);
        if (organizationId is null)
            return new(OperationStatus.NotFound, null);
        if (!await accessControlService.HasOrganizationPermissionAsync(
                userId,
                organizationId.Value,
                "batch.event.create",
                cancellationToken))
            return new(OperationStatus.Forbidden, null);

        return new(
            OperationStatus.InvalidInput,
            new
            {
                code = "EVENT_SCHEMA_APPROVAL_REQUIRED",
                eventType = request.EventType,
                message = "Only the ordinary BATCH_CREATED schema is approved for implementation. This EventType is not enabled."
            });
    }

    public OperationResult<object> RejectUnapprovedLateEvent(
        long batchId,
        long userId,
        CreateLateEventRequest request)
    {
        return new(
            OperationStatus.InvalidInput,
            new
            {
                code = "LATE_EVENT_APPROVAL_GATE_REQUIRED",
                eventType = request.EventType,
                message = "Late Event infrastructure is present, but no unapproved payload may be used. Field-level schema and approval must be completed."
            });
    }
}
