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

public sealed class RecallService(
    ApplicationDbContext context,
    IAccessControlService accessControlService,
    IHashChainService hashChainService) : IRecallService
{
    public async Task<OperationResult<RecallCreationResponse>> CreateAsync(
        long actorId,
        CreateRecallRequest request,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (!long.TryParse(request.BatchId, NumberStyles.None, CultureInfo.InvariantCulture, out var batchId) ||
            batchId <= 0)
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
        var existing = await context.RecallBatches
            .Where(item => item.BatchId == batchId)
            .Join(context.Recalls,
                rb => rb.RecallId,
                r => r.RecallId,
                (rb, r) => r)
            .Where(recall => recall.Status == "OPEN")
            .SingleOrDefaultAsync(cancellationToken);
        if (existing is not null)
            return new(OperationStatus.Conflict, null);

        var scope = await context.RecallScopes.OrderBy(item => item.RecallScopeId)
            .FirstOrDefaultAsync(cancellationToken);
        if (scope is null)
        {
            scope = new RecallScope
            {
                ScopeName = "GENERAL",
                Description = "General Stage 4 recall scope"
            };
            context.RecallScopes.Add(scope);
            await context.SaveChangesAsync(cancellationToken);
        }

        var now = DateTimeOffset.FromUnixTimeMilliseconds(
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        var recall = new Recall
        {
            RecallScopeId = scope.RecallScopeId,
            Reason = request.Reason,
            PublicReason = request.PublicReason,
            PublicInstruction = request.PublicInstruction,
            Status = "OPEN",
            CreatedBy = actorId,
            CreatedAt = now.UtcDateTime
        };
        context.Recalls.Add(recall);
        await context.SaveChangesAsync(cancellationToken);

        var append = await hashChainService.AppendAsync(
            new AppendEventRequest(
                batchId,
                actorId,
                batch.OrganizationId,
                "RECALLED",
                now,
                JsonSerializer.SerializeToElement(new
                {
                    RecallId = recall.RecallId.ToString(CultureInfo.InvariantCulture),
                    Reason = request.Reason,
                    PublicReason = request.PublicReason,
                    PublicInstruction = request.PublicInstruction,
                    Status = "OPEN"
                }),
                "1.0",
                idempotencyKey),
            cancellationToken);

        context.RecallBatches.Add(new RecallBatch
        {
            RecallId = recall.RecallId,
            BatchId = batchId,
            Status = "PENDING",
            UnitId = batch.UnitId
        });
        batch.RecallStatus = "RECALLED";
        context.AuditLogs.Add(new AuditLog
        {
            UserId = actorId,
            OrganizationId = batch.OrganizationId,
            ActionCode = "RECALLED",
            EntityName = "Recall",
            EntityId = recall.RecallId.ToString(CultureInfo.InvariantCulture),
            ActionTime = now.UtcDateTime,
            Details = $"BatchId={batchId};EventId={append.EventId}"
        });
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new(
            OperationStatus.Success,
            new RecallCreationResponse(
                recall.RecallId.ToString(CultureInfo.InvariantCulture),
                batchId.ToString(CultureInfo.InvariantCulture),
                append.EventId.ToString(CultureInfo.InvariantCulture),
                append.ChainSequence.ToString(CultureInfo.InvariantCulture),
                "OPEN",
                recall.PublicReason,
                recall.PublicInstruction));
    }
}
