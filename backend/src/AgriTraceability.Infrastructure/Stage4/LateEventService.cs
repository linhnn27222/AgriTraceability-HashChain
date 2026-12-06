using System.Data;
using System.Globalization;
using System.Text.Json;
using AgriTraceability.Application.Common;
using AgriTraceability.Application.DTOs;
using AgriTraceability.Application.Interfaces;
using AgriTraceability.Domain.Entities;
using AgriTraceability.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace AgriTraceability.Infrastructure.Stage4;

public sealed class LateEventService(
    ApplicationDbContext context,
    IAccessControlService accessControlService,
    IHashChainService hashChainService) : ILateEventService
{
    private const string EventCreatePermission = "batch.event.create";

    public static bool IsLateEvent(
        DateTimeOffset recordedAt,
        DateTimeOffset eventTime)
    {
        return recordedAt - eventTime > TimeSpan.FromHours(24);
    }

    public async Task<OperationResult<LateEventRequestResponse>> SubmitAsync(
        long userId,
        long batchId,
        CreateLateEventRequest request,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (request.EventTime.UtcDateTime.Ticks % TimeSpan.TicksPerMillisecond != 0)
            return new(OperationStatus.InvalidInput, null);

        var batch = await context.Batches.AsNoTracking()
            .Where(item => item.BatchId == batchId)
            .Select(item => new { item.BatchId, item.OrganizationId })
            .SingleOrDefaultAsync(cancellationToken);
        if (batch is null)
            return new(OperationStatus.NotFound, null);

        if (!await accessControlService.HasOrganizationPermissionAsync(
                userId,
                batch.OrganizationId,
                EventCreatePermission,
                cancellationToken))
            return new(OperationStatus.Forbidden, null);

        var type = await context.EventTypeConfigs.AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.EventTypeCode == request.EventType && item.IsActive,
                cancellationToken);
        if (type is null)
            return new(OperationStatus.InvalidInput, null);

        if (!IsApprovedProductionEventType(request.EventType))
            return new(OperationStatus.InvalidInput, null);

        var now = DateTimeOffset.FromUnixTimeMilliseconds(
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        if (!IsLateEvent(now, request.EventTime))
            return new(OperationStatus.InvalidInput, null);

        await using var transaction = await context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var submittedAt = now.UtcDateTime;
        var lateRequest = new LateEventRequest
        {
            BatchId = batchId,
            EventTypeId = type.EventTypeId,
            EventTime = request.EventTime.UtcDateTime,
            SubmittedAt = submittedAt,
            SubmittedBy = userId,
            OrganizationId = batch.OrganizationId,
            LocationText = request.Location,
            Description = request.Description,
            EventData = request.EventData.GetRawText(),
            LateReason = request.LateReason,
            ApprovalStatus = "PENDING"
        };
        context.LateEventRequests.Add(lateRequest);
        context.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            OrganizationId = batch.OrganizationId,
            ActionCode = "LATE_EVENT_REQUEST_SUBMITTED",
            EntityName = "LateEventRequest",
            EntityId = "PENDING",
            ActionTime = submittedAt,
            Details = $"BatchId={batchId};EventType={request.EventType}"
        });
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new(
            OperationStatus.Success,
            new LateEventRequestResponse(
                lateRequest.LateEventRequestId.ToString(CultureInfo.InvariantCulture),
                lateRequest.ApprovalStatus,
                new DateTimeOffset(lateRequest.SubmittedAt, TimeSpan.Zero),
                request.EventType,
                request.EventTime));
    }

    public async Task<OperationResult<LateEventDecisionResponse>> ApproveOrRejectAsync(
        long adminUserId,
        long requestId,
        LateEventApprovalRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return new(OperationStatus.InvalidInput, null);

        await using var transaction = await context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var lateRequest = await context.LateEventRequests
            .FromSqlInterpolated(
                $"SELECT * FROM [LateEventRequest] WITH (UPDLOCK,HOLDLOCK) WHERE [LateEventRequestId]={requestId}")
            .SingleOrDefaultAsync(cancellationToken);
        if (lateRequest is null)
            return new(OperationStatus.NotFound, null);
        if (lateRequest.ApprovalStatus != "PENDING")
            return new(OperationStatus.Conflict, null);
        if (lateRequest.SubmittedBy == adminUserId)
            return new(OperationStatus.Forbidden, null);

        var admin = await accessControlService.HasOrganizationRoleAsync(
            adminUserId,
            lateRequest.OrganizationId,
            "Administrator",
            cancellationToken);
        if (!admin)
            return new(OperationStatus.Forbidden, null);

        var now = DateTimeOffset.FromUnixTimeMilliseconds(
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()).UtcDateTime;
        if (request.Decision == "REJECT")
        {
            lateRequest.ApprovalStatus = "REJECTED";
            lateRequest.ReviewedBy = adminUserId;
            lateRequest.ReviewedAt = now;
            lateRequest.RejectionReason = request.Reason;
            lateRequest.DecisionOperation = "REJECT";
            lateRequest.ApprovalIdempotencyKey = idempotencyKey;
            context.AuditLogs.Add(new AuditLog
            {
                UserId = adminUserId,
                OrganizationId = lateRequest.OrganizationId,
                ActionCode = "LATE_EVENT_REQUEST_REJECTED",
                EntityName = "LateEventRequest",
                EntityId = requestId.ToString(CultureInfo.InvariantCulture),
                ActionTime = now
            });
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new(
                OperationStatus.Success,
                new LateEventDecisionResponse(
                    requestId.ToString(CultureInfo.InvariantCulture),
                    "REJECTED",
                    request.Reason,
                    null,
                    null));
        }

        if (request.Decision != "APPROVE")
            return new(OperationStatus.InvalidInput, null);

        var eventType = await context.EventTypeConfigs.AsNoTracking()
            .Where(item => item.EventTypeId == lateRequest.EventTypeId)
            .Select(item => item.EventTypeCode)
            .SingleAsync(cancellationToken);
        if (!IsApprovedProductionEventType(eventType))
            return new(OperationStatus.InvalidInput, null);

        using var payloadDocument = JsonDocument.Parse(lateRequest.EventData);
        var append = await hashChainService.AppendAsync(
            new AppendEventRequest(
                lateRequest.BatchId,
                lateRequest.SubmittedBy,
                lateRequest.OrganizationId,
                eventType,
                new DateTimeOffset(lateRequest.EventTime, TimeSpan.Zero),
                payloadDocument.RootElement,
                "1.0",
                idempotencyKey),
            cancellationToken);

        lateRequest.ApprovalStatus = "APPROVED";
        lateRequest.ReviewedBy = adminUserId;
        lateRequest.ReviewedAt = now;
        lateRequest.DecisionOperation = "APPROVE";
        lateRequest.ApprovalIdempotencyKey = idempotencyKey;
        lateRequest.ApprovedEventId = append.EventId;
        context.AuditLogs.Add(new AuditLog
        {
            UserId = adminUserId,
            OrganizationId = lateRequest.OrganizationId,
            ActionCode = "LATE_EVENT_REQUEST_APPROVED",
            EntityName = "LateEventRequest",
            EntityId = requestId.ToString(CultureInfo.InvariantCulture),
            ActionTime = now,
            Details = $"EventId={append.EventId};ChainSequence={append.ChainSequence}"
        });
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new(
            OperationStatus.Success,
            new LateEventDecisionResponse(
                requestId.ToString(CultureInfo.InvariantCulture),
                "APPROVED",
                null,
                append.EventId.ToString(CultureInfo.InvariantCulture),
                append.ChainSequence.ToString(CultureInfo.InvariantCulture)));
    }

    private static bool IsApprovedProductionEventType(string eventType)
    {
        // Only normal Batch genesis is approved; generic/late Event append remains gated.
        return false;
    }
}
