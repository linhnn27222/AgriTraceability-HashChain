using System.Data;
using AgriTraceability.Application.Interfaces;
using AgriTraceability.Domain.Entities;
using AgriTraceability.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace AgriTraceability.Infrastructure.Integrity;

public sealed class RecoveryService(
    ApplicationDbContext context,
    IIntegrityVerificationService verificationService) : IRecoveryService
{
    public async Task<RecoveryResult> BeginAsync(
        BeginRecoveryRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.BackupReference))
            throw new ArgumentException("BackupReference is required.");

        await using var transaction = await context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);
        await RecoveryMaintenanceLock.AcquireExclusiveAsync(context, cancellationToken);

        var currentStatus = await context.RecoveryOperations
            .AsNoTracking()
            .OrderByDescending(operation => operation.RecoveryOperationId)
            .Select(operation => operation.RecoveryStatus)
            .FirstOrDefaultAsync(cancellationToken);
        if (currentStatus is "STARTED" or "RESTORING" or "VERIFYING")
            throw new InvalidOperationException("A recovery operation is already in progress.");

        var operation = new RecoveryOperation
        {
            BackupReference = request.BackupReference,
            InitiatedBy = request.InitiatedBy,
            StartedAt = DateTime.UtcNow,
            RecoveryStatus = "STARTED"
        };
        context.RecoveryOperations.Add(operation);
        await context.SaveChangesAsync(cancellationToken);
        AddAuditLog(operation, "RECOVERY_BEGIN", "STARTED");
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new RecoveryResult(
            operation.RecoveryOperationId,
            operation.RecoveryStatus,
            "UNABLE_TO_VERIFY",
            null);
    }

    public async Task<RecoveryResult> CompleteAsync(
        CompleteRecoveryRequest request,
        CancellationToken cancellationToken)
    {
        if (request.BatchIds is null || request.BatchIds.Length == 0)
            throw new ArgumentException("At least one recovered Batch is required.");

        await using var transaction = await context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);
        await RecoveryMaintenanceLock.AcquireExclusiveAsync(context, cancellationToken);

        var operation = await context.RecoveryOperations
            .SingleOrDefaultAsync(
                item => item.RecoveryOperationId == request.RecoveryOperationId,
                cancellationToken);
        if (operation is null)
            throw new KeyNotFoundException("Recovery operation not found.");
        if (operation.RecoveryStatus != "STARTED")
            throw new InvalidOperationException("Recovery operation is not in STARTED status.");

        operation.RecoveryStatus = "VERIFYING";
        await context.SaveChangesAsync(cancellationToken);

        IntegrityVerificationStatus? failedStatus = null;
        string? failureReason = null;
        foreach (var batchId in request.BatchIds.Distinct())
        {
            var result = await verificationService.VerifyAsync(
                new VerifyBatchRequest(
                    batchId,
                    operation.InitiatedBy,
                    null,
                    null,
                    true),
                cancellationToken);
            operation.ComparedCheckpointId ??= result.CheckpointId;
            if (result.Status != IntegrityVerificationStatus.Valid)
            {
                failedStatus ??= result.Status;
                failureReason ??=
                    $"Batch {batchId}: {result.Status} at {result.FailureLocation ?? "verification"}";
            }
        }

        if (failedStatus.HasValue)
        {
            operation.RecoveryStatus = "FAILED";
            operation.VerificationStatus = failedStatus.Value switch
            {
                IntegrityVerificationStatus.Invalid => "INVALID",
                _ => "UNABLE_TO_VERIFY"
            };
            operation.VerificationDetails = failureReason;
            operation.FailureReason = failureReason;
            operation.CompletedAt = DateTime.UtcNow;
            AddAuditLog(operation, "RECOVERY_COMPLETE", operation.VerificationStatus);
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new RecoveryResult(
                operation.RecoveryOperationId,
                operation.RecoveryStatus,
                operation.VerificationStatus,
                failureReason);
        }

        operation.RecoveryStatus = "SUCCEEDED";
        operation.VerificationStatus = "VALID";
        operation.VerificationDetails =
            "Strict recovery verification passed for all specified Batches and required checkpoints.";
        operation.CompletedAt = DateTime.UtcNow;
        AddAuditLog(operation, "RECOVERY_COMPLETE", "VALID");
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new RecoveryResult(
            operation.RecoveryOperationId,
            operation.RecoveryStatus,
            operation.VerificationStatus,
            null);
    }

    private void AddAuditLog(RecoveryOperation operation, string actionCode, string status)
    {
        context.AuditLogs.Add(new AuditLog
        {
            UserId = operation.InitiatedBy,
            ActionCode = actionCode,
            EntityName = "RecoveryOperation",
            EntityId = operation.RecoveryOperationId.ToString(),
            ActionTime = DateTime.UtcNow,
            Details = $"BackupReference={operation.BackupReference};Status={status}"
        });
    }
}
