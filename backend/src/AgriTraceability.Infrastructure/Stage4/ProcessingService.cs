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

public sealed class ProcessingService(
    ApplicationDbContext context,
    IAccessControlService accessControlService,
    IHashChainService hashChainService) : IStage4ProcessingService
{
    public async Task<OperationResult<QualityInspectionResponse>> CreateQualityInspectionAsync(
        long actorId,
        long batchId,
        CreateQualityInspectionRequest request,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (request.InspectionTime.UtcDateTime.Ticks % TimeSpan.TicksPerMillisecond != 0)
            return new(OperationStatus.InvalidInput, null);

        var batch = await context.Batches.AsNoTracking()
            .SingleOrDefaultAsync(item => item.BatchId == batchId, cancellationToken);
        if (batch is null)
            return new(OperationStatus.NotFound, null);
        if (!await accessControlService.HasOrganizationPermissionAsync(
                actorId,
                batch.OrganizationId,
                "batch.event.create",
                cancellationToken))
            return new(OperationStatus.Forbidden, null);

        await using var transaction = await context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var inspectionPayload = JsonSerializer.SerializeToElement(new
        {
            CriteriaName = request.CriteriaName,
            ResultStatus = request.ResultStatus,
            ResultDescription = request.ResultDescription,
            EvidenceReference = request.EvidenceReference
        });
        var append = await hashChainService.AppendAsync(
            new AppendEventRequest(
                batchId,
                actorId,
                batch.OrganizationId,
                "QUALITY_CHECKED",
                request.InspectionTime,
                inspectionPayload,
                "1.0",
                idempotencyKey),
            cancellationToken);

        var inspection = new QualityInspection
        {
            BatchId = batchId,
            EventId = append.EventId,
            InspectorUserId = actorId,
            InspectionTime = request.InspectionTime.UtcDateTime,
            CriteriaName = request.CriteriaName,
            ResultStatus = request.ResultStatus,
            ResultDescription = request.ResultDescription,
            EvidenceReference = request.EvidenceReference
        };
        context.QualityInspections.Add(inspection);
        context.AuditLogs.Add(new AuditLog
        {
            UserId = actorId,
            OrganizationId = batch.OrganizationId,
            ActionCode = "QUALITY_CHECKED",
            EntityName = "QualityInspection",
            EntityId = "PENDING",
            ActionTime = append.RecordedAt.UtcDateTime,
            Details = $"BatchId={batchId};EventId={append.EventId};ChainSequence={append.ChainSequence}"
        });
        await context.SaveChangesAsync(cancellationToken);
        var audit = context.AuditLogs
            .Local
            .Single(item => item.ActionCode == "QUALITY_CHECKED");
        audit.EntityId = inspection.InspectionId.ToString(CultureInfo.InvariantCulture);
        await transaction.CommitAsync(cancellationToken);

        return new(
            OperationStatus.Success,
            new QualityInspectionResponse(
                inspection.InspectionId.ToString(CultureInfo.InvariantCulture),
                batchId.ToString(CultureInfo.InvariantCulture),
                append.EventId.ToString(CultureInfo.InvariantCulture),
                append.ChainSequence.ToString(CultureInfo.InvariantCulture),
                request.ResultStatus,
                append.RecordedAt));
    }
}
