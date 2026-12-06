using System.Text.Json;
using AgriTraceability.Application.Interfaces;
using AgriTraceability.Domain.Entities;
using AgriTraceability.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace AgriTraceability.Infrastructure.Integrity;

public sealed class CheckpointService(
    ApplicationDbContext context,
    IIntegrityVerificationService verificationService,
    ICheckpointStore checkpointStore) : ICheckpointService
{
    public async Task<CreateCheckpointResult> CreateAsync(
        CreateCheckpointRequest request,
        CancellationToken cancellationToken)
    {
        if (request.CheckpointId == Guid.Empty)
            throw new ArgumentException("CheckpointId must not be empty.", nameof(request));
        if (request.ChainSequence < 1)
            throw new ArgumentOutOfRangeException(nameof(request), "ChainSequence must be at least 1.");

        var existingMirror = await context.CheckpointMirrors
            .SingleOrDefaultAsync(
                item => item.CheckpointId == request.CheckpointId,
                cancellationToken);
        if (existingMirror is not null &&
            (existingMirror.BatchId != request.BatchId ||
             existingMirror.ChainSequence != request.ChainSequence))
            throw new InvalidOperationException("CheckpointId is already associated with a different chain position.");

        var verification = await verificationService.VerifyAsync(
            new VerifyBatchRequest(
                request.BatchId,
                request.CreatedBy,
                1,
                request.ChainSequence,
                false),
            cancellationToken);
        if (verification.Status != IntegrityVerificationStatus.Valid)
            throw new InvalidOperationException(
                $"Checkpoint creation requires a VALID chain; verification returned {verification.Status}.");

        var chainHash = await context.TraceabilityEvents
            .AsNoTracking()
            .Where(item =>
                item.BatchId == request.BatchId &&
                item.ChainSequence == request.ChainSequence)
            .Select(item => item.CurrentHash)
            .SingleOrDefaultAsync(cancellationToken);
        if (chainHash is null)
            throw new InvalidOperationException("No chain event exists at the requested checkpoint position.");

        if (existingMirror is not null &&
            !string.Equals(existingMirror.CheckpointHash, chainHash, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("CheckpointId is already associated with a different chain hash.");

        var objectKey = $"checkpoints/{request.CheckpointId:N}.json";
        var objectContent = SerializeCheckpoint(chainHash, request.ChainSequence);
        var authoritativeContent = await checkpointStore.ReadAsync(objectKey, cancellationToken);
        if (authoritativeContent is null)
        {
            await checkpointStore.WriteAsync(objectKey, objectContent, cancellationToken);
            authoritativeContent = await checkpointStore.ReadAsync(objectKey, cancellationToken);
        }

        if (authoritativeContent is null ||
            !authoritativeContent.AsSpan().SequenceEqual(objectContent))
            throw new InvalidOperationException(
                "Authoritative checkpoint read-back did not match the requested checkpoint; SQL mirror was not updated.");

        if (existingMirror is null)
        {
            existingMirror = new CheckpointMirror
            {
                CheckpointId = request.CheckpointId,
                BatchId = request.BatchId,
                ChainSequence = request.ChainSequence,
                CheckpointHash = chainHash,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = request.CreatedBy,
                ObjectKey = objectKey,
                MirrorStatus = "SYNCED"
            };
            context.CheckpointMirrors.Add(existingMirror);
        }
        else
        {
            if (!string.Equals(existingMirror.ObjectKey, objectKey, StringComparison.Ordinal))
                throw new InvalidOperationException("CheckpointId is already associated with a different object key.");
            existingMirror.MirrorStatus = "SYNCED";
        }

        context.AuditLogs.Add(new AuditLog
        {
            UserId = request.CreatedBy,
            ActionCode = "CHECKPOINT_CREATE",
            EntityName = "CheckpointMirror",
            EntityId = request.CheckpointId.ToString("D"),
            ActionTime = DateTime.UtcNow,
            Details = $"BatchId={request.BatchId};ChainSequence={request.ChainSequence}"
        });
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            throw new CheckpointMirrorPersistenceException(
                request.CheckpointId,
                objectKey,
                ex);
        }

        return new CreateCheckpointResult(
            request.CheckpointId,
            request.BatchId,
            request.ChainSequence,
            chainHash,
            objectKey,
            existingMirror.MirrorStatus);
    }

    private static byte[] SerializeCheckpoint(string checkpointHash, long chainSequence)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            writer.WriteString("checkpointHash", checkpointHash);
            writer.WriteNumber("chainSequence", chainSequence);
            writer.WriteEndObject();
        }

        return stream.ToArray();
    }
}

public sealed class CheckpointMirrorPersistenceException(
    Guid checkpointId,
    string objectKey,
    Exception innerException)
    : Exception(
        $"Authoritative checkpoint {checkpointId:D} exists at '{objectKey}', but its SQL mirror could not be saved. Retry with the same CheckpointId to reconcile.",
        innerException)
{
    public Guid CheckpointId { get; } = checkpointId;
    public string ObjectKey { get; } = objectKey;
}
