using System.Text.Json;
using AgriTraceability.Application.Interfaces;
using AgriTraceability.Domain.Entities;
using AgriTraceability.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace AgriTraceability.Infrastructure.Integrity;

public sealed class IntegrityVerificationService(
    ApplicationDbContext context,
    IHashService hashService,
    ICheckpointStore checkpointStore) : IIntegrityVerificationService
{
    public async Task<VerifyBatchResult> VerifyAsync(
        VerifyBatchRequest request,
        CancellationToken cancellationToken)
    {
        if (request.FromSequence.HasValue && request.ToSequence.HasValue &&
            request.FromSequence.Value > request.ToSequence.Value)
        {
            return await SaveHistoryAsync(
                request,
                IntegrityVerificationStatus.Invalid,
                "CHAIN_ONLY",
                null,
                null,
                request.FromSequence ?? 1,
                request.ToSequence ?? 0,
                null,
                "InvalidScope",
                "Scope start sequence is greater than scope end sequence.",
                null,
                cancellationToken);
        }

        var batchExists = await context.Batches
            .AsNoTracking()
            .AnyAsync(batch => batch.BatchId == request.BatchId, cancellationToken);
        if (!batchExists)
            return await SaveHistoryAsync(
                request,
                IntegrityVerificationStatus.Invalid,
                "CHAIN_ONLY",
                null,
                null,
                request.FromSequence ?? 1,
                request.ToSequence ?? 0,
                null,
                "BatchNotFound",
                "Batch does not exist.",
                null,
                cancellationToken);

        var events = await context.TraceabilityEvents
            .AsNoTracking()
            .Where(item => item.BatchId == request.BatchId)
            .Join(context.EventTypeConfigs.AsNoTracking(),
                item => item.EventTypeId,
                type => type.EventTypeId,
                (item, type) => new
                {
                    item.EventId,
                    item.BatchId,
                    EventType = type.EventTypeCode,
                    item.ChainSequence,
                    item.EventTime,
                    item.RecordedAt,
                    item.ActorId,
                    item.OrganizationId,
                    item.EventData,
                    item.PreviousHash,
                    item.CurrentHash,
                    item.SchemaVersion,
                    item.CanonicalizationVersion
                })
            .Where(item =>
                (!request.FromSequence.HasValue || item.ChainSequence >= request.FromSequence.Value) &&
                (!request.ToSequence.HasValue || item.ChainSequence <= request.ToSequence.Value))
            .OrderBy(item => item.ChainSequence)
            .ToListAsync(cancellationToken);

        var scopeStart = request.FromSequence ?? (events.Count == 0 ? 1 : events.Min(item => item.ChainSequence));
        var scopeEnd = request.ToSequence ?? (events.Count == 0 ? 0 : events.Max(item => item.ChainSequence));

        if (events.Count == 0)
            return await SaveHistoryAsync(
                request,
                IntegrityVerificationStatus.Invalid,
                "CHAIN_ONLY",
                null,
                null,
                scopeStart,
                scopeEnd,
                null,
                "MissingGenesis",
                "No chain events exist in the requested scope.",
                null,
                cancellationToken);

        string? previousHash = null;
        if (scopeStart > 1)
        {
            previousHash = await context.TraceabilityEvents
                .AsNoTracking()
                .Where(item => item.BatchId == request.BatchId &&
                               item.ChainSequence == scopeStart - 1)
                .Select(item => item.CurrentHash)
                .SingleOrDefaultAsync(cancellationToken);
            if (previousHash is null)
                return await SaveHistoryAsync(
                    request,
                    IntegrityVerificationStatus.Invalid,
                    "CHAIN_ONLY",
                    null,
                    null,
                    scopeStart,
                    scopeEnd,
                    scopeStart - 1,
                    "MissingPreviousEvent",
                    "Cannot verify a partial scope because the preceding event is missing.",
                    null,
                    cancellationToken);
        }

        long expectedSequence = scopeStart;
        foreach (var item in events)
        {
            if (item.ChainSequence != expectedSequence)
                return await SaveHistoryAsync(
                    request,
                    IntegrityVerificationStatus.Invalid,
                    "CHAIN_ONLY",
                    null,
                    null,
                    scopeStart,
                    scopeEnd,
                    item.ChainSequence,
                    "ChainSequence",
                    $"Expected sequence {expectedSequence}, found {item.ChainSequence}.",
                    null,
                    cancellationToken);

            if (expectedSequence == 1)
            {
                if (item.PreviousHash != "GENESIS")
                    return await SaveHistoryAsync(
                        request,
                        IntegrityVerificationStatus.Invalid,
                        "CHAIN_ONLY",
                        null,
                        null,
                        scopeStart,
                        scopeEnd,
                        item.ChainSequence,
                        "Genesis",
                        "Genesis PreviousHash must be GENESIS.",
                        null,
                        cancellationToken);
            }
            else if (!string.Equals(item.PreviousHash, previousHash, StringComparison.Ordinal))
            {
                return await SaveHistoryAsync(
                    request,
                    IntegrityVerificationStatus.Invalid,
                    "CHAIN_ONLY",
                    null,
                    null,
                    scopeStart,
                    scopeEnd,
                    item.ChainSequence,
                    "PreviousHash",
                    "PreviousHash does not match the preceding CurrentHash.",
                    null,
                    cancellationToken);
            }

            if (item.CanonicalizationVersion != "1.0" ||
                item.SchemaVersion != "1.0")
                return await SaveHistoryAsync(
                    request,
                    IntegrityVerificationStatus.UnableToVerify,
                    "CHAIN_ONLY",
                    null,
                    null,
                    scopeStart,
                    scopeEnd,
                    item.ChainSequence,
                    "UnsupportedVersion",
                    "Stored SchemaVersion/CanonicalizationVersion cannot be verified by this profile.",
                    null,
                    cancellationToken);

            string computedHash;
            string canonicalEnvelope = string.Empty;
            try
            {
                using var payloadDocument = JsonDocument.Parse(item.EventData);
                var envelope = new EventEnvelope(
                    item.SchemaVersion,
                    item.EventId.ToString(),
                    item.BatchId.ToString(),
                    item.EventType,
                    item.OrganizationId.ToString(),
                    item.ActorId.ToString(),
                    DateTime.SpecifyKind(item.EventTime, DateTimeKind.Utc)
                        .ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'"),
                    DateTime.SpecifyKind(item.RecordedAt, DateTimeKind.Utc)
                        .ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'"),
                    item.ChainSequence.ToString(),
                    item.PreviousHash,
                    payloadDocument.RootElement.Clone());
                computedHash = hashService.ComputeHash(envelope);
                canonicalEnvelope = hashService.Canonicalize(envelope);
            }
            catch (JsonException ex)
            {
                return await SaveHistoryAsync(
                    request,
                    IntegrityVerificationStatus.Invalid,
                    "CHAIN_ONLY",
                    null,
                    null,
                    scopeStart,
                    scopeEnd,
                    item.ChainSequence,
                    "Payload",
                    "Stored EventData is not valid JSON: " + ex.Message,
                    null,
                    cancellationToken);
            }
            catch (ArgumentException ex)
            {
                return await SaveHistoryAsync(
                    request,
                    IntegrityVerificationStatus.Invalid,
                    "CHAIN_ONLY",
                    null,
                    null,
                    scopeStart,
                    scopeEnd,
                    item.ChainSequence,
                    "CanonicalEnvelope",
                    ex.Message,
                    null,
                    cancellationToken);
            }

            if (!string.Equals(computedHash, item.CurrentHash, StringComparison.OrdinalIgnoreCase))
                return await SaveHistoryAsync(
                    request,
                    IntegrityVerificationStatus.Invalid,
                    "CHAIN_ONLY",
                    null,
                    null,
                    scopeStart,
                    scopeEnd,
                    item.ChainSequence,
                    "CurrentHash",
                    $"Computed EventHash {computedHash} does not match stored CurrentHash {item.CurrentHash}. Canonical={canonicalEnvelope}",
                    null,
                    cancellationToken);

            previousHash = item.CurrentHash;
            expectedSequence++;
        }

        var checkpoint = await context.CheckpointMirrors
            .AsNoTracking()
            .Where(row =>
                row.BatchId == request.BatchId &&
                row.ChainSequence >= scopeStart &&
                row.ChainSequence <= scopeEnd)
            .OrderByDescending(row => row.ChainSequence)
            .ThenBy(row => row.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (checkpoint is not null)
        {
            if (checkpoint.MirrorStatus != "SYNCED")
            {
                if (request.CheckpointRequired)
                    return await SaveHistoryAsync(
                        request,
                        IntegrityVerificationStatus.UnableToVerify,
                        "CHECKPOINT",
                        checkpoint.CheckpointId,
                        "RECONCILIATION_REQUIRED",
                        scopeStart,
                        scopeEnd,
                        checkpoint.ChainSequence,
                        "CheckpointMirror",
                        "Checkpoint mirror is not reconciled.",
                        "Authoritative checkpoint object was not verified.",
                        cancellationToken);
            }

            byte[]? authoritativeObject;
            try
            {
                authoritativeObject = await checkpointStore.ReadAsync(
                    checkpoint.ObjectKey,
                    cancellationToken);
            }
            catch (Exception ex) when (
                ex is Minio.Exceptions.MinioException or
                System.Net.Http.HttpRequestException or
                System.Net.Sockets.SocketException or
                TimeoutException or
                CheckpointStoreNotConfiguredException ||
                ex is CheckpointBucketMissingException ||
                ex is OperationCanceledException && !cancellationToken.IsCancellationRequested)
            {
                if (request.CheckpointRequired)
                    return await SaveHistoryAsync(
                        request,
                        IntegrityVerificationStatus.UnableToVerify,
                        "CHECKPOINT",
                        checkpoint.CheckpointId,
                        "UNAVAILABLE",
                        scopeStart,
                        scopeEnd,
                        checkpoint.ChainSequence,
                        "CheckpointStore",
                        "Authoritative checkpoint store is unavailable.",
                        "No VERIFIED result is returned.",
                        cancellationToken);

                return await SaveHistoryAsync(
                    request,
                    IntegrityVerificationStatus.Valid,
                    "CHAIN_ONLY",
                    checkpoint.CheckpointId,
                    "UNAVAILABLE",
                    scopeStart,
                    scopeEnd,
                    null,
                    null,
                    "Checkpoint is unavailable; verification basis is chain-only.",
                    "Checkpoint store unavailable.",
                    cancellationToken);
            }

            if (authoritativeObject is null)
            {
                if (request.CheckpointRequired)
                    return await SaveHistoryAsync(
                        request,
                        IntegrityVerificationStatus.UnableToVerify,
                        "CHECKPOINT",
                        checkpoint.CheckpointId,
                        "MISSING",
                        scopeStart,
                        scopeEnd,
                        checkpoint.ChainSequence,
                        "CheckpointStore",
                        "Authoritative checkpoint object is missing.",
                        "No VERIFIED result is returned.",
                        cancellationToken);

                return await SaveHistoryAsync(
                    request,
                    IntegrityVerificationStatus.Valid,
                    "CHAIN_ONLY",
                    checkpoint.CheckpointId,
                    "MISSING",
                    scopeStart,
                    scopeEnd,
                    null,
                    null,
                    "Checkpoint object is missing; verification basis is chain-only.",
                    "Authoritative checkpoint object missing.",
                    cancellationToken);
            }

            var objectText = System.Text.Encoding.UTF8.GetString(authoritativeObject);
            JsonElement root;
            try
            {
                using var objectDocument = JsonDocument.Parse(objectText);
                root = objectDocument.RootElement.Clone();
            }
            catch (JsonException)
            {
                return await SaveHistoryAsync(
                    request,
                    IntegrityVerificationStatus.Invalid,
                    "CHECKPOINT",
                    checkpoint.CheckpointId,
                    "INVALID",
                    scopeStart,
                    scopeEnd,
                    checkpoint.ChainSequence,
                    "CheckpointObject",
                    "Checkpoint object is not valid JSON.",
                    null,
                    cancellationToken);
            }

            if (!root.TryGetProperty("checkpointHash", out var hashElement) ||
                hashElement.ValueKind != JsonValueKind.String ||
                !root.TryGetProperty("chainSequence", out var sequenceElement) ||
                sequenceElement.ValueKind != JsonValueKind.Number ||
                !sequenceElement.TryGetInt64(out var objectSequence))
            {
                return await SaveHistoryAsync(
                    request,
                    IntegrityVerificationStatus.Invalid,
                    "CHECKPOINT",
                    checkpoint.CheckpointId,
                    "INVALID",
                    scopeStart,
                    scopeEnd,
                    checkpoint.ChainSequence,
                    "CheckpointObject",
                    "Checkpoint object does not contain checkpointHash and chainSequence.",
                    null,
                    cancellationToken);
            }

            var objectHash = hashElement.GetString();
            if (objectSequence != checkpoint.ChainSequence ||
                !string.Equals(objectHash, checkpoint.CheckpointHash, StringComparison.OrdinalIgnoreCase))
            {
                return await SaveHistoryAsync(
                    request,
                    IntegrityVerificationStatus.Invalid,
                    "CHECKPOINT",
                    checkpoint.CheckpointId,
                    "MISMATCH",
                    scopeStart,
                    scopeEnd,
                    checkpoint.ChainSequence,
                    "CheckpointObject",
                    "Checkpoint object position or hash does not match SQL mirror.",
                    null,
                    cancellationToken);
            }

            var checkpointEventHash = events
                .Where(item => item.ChainSequence == checkpoint.ChainSequence)
                .Select(item => item.CurrentHash)
                .SingleOrDefault();
            if (checkpointEventHash is null ||
                !string.Equals(checkpointEventHash, objectHash, StringComparison.OrdinalIgnoreCase))
                return await SaveHistoryAsync(
                    request,
                    IntegrityVerificationStatus.Invalid,
                    "CHECKPOINT",
                    checkpoint.CheckpointId,
                    "MISMATCH",
                    scopeStart,
                    scopeEnd,
                    checkpoint.ChainSequence,
                    "CheckpointHash",
                    "Checkpoint hash does not match the verified chain at the checkpoint sequence.",
                    null,
                    cancellationToken);

            return await SaveHistoryAsync(
                request,
                IntegrityVerificationStatus.Valid,
                "CHECKPOINT",
                checkpoint.CheckpointId,
                "VALID",
                scopeStart,
                scopeEnd,
                null,
                null,
                "Checkpoint and chain verification succeeded.",
                null,
                cancellationToken);
        }

        if (request.CheckpointRequired)
            return await SaveHistoryAsync(
                request,
                IntegrityVerificationStatus.UnableToVerify,
                "CHECKPOINT",
                null,
                "MISSING",
                scopeStart,
                scopeEnd,
                null,
                "Checkpoint",
                "A required checkpoint is missing.",
                "No VERIFIED result is returned.",
                cancellationToken);

        return await SaveHistoryAsync(
            request,
            IntegrityVerificationStatus.Valid,
            "CHAIN_ONLY",
            null,
            "NONE",
            scopeStart,
            scopeEnd,
            null,
            null,
            "All events in the scope have valid continuity and hashes.",
            "Chain-only verification does not prove independent checkpoint protection.",
            cancellationToken);
    }

    private async Task<VerifyBatchResult> SaveHistoryAsync(
        VerifyBatchRequest request,
        IntegrityVerificationStatus status,
        string basis,
        Guid? checkpointId,
        string? checkpointStatus,
        long scopeStart,
        long scopeEnd,
        long? failureSequence,
        string? failureLocation,
        string? details,
        string? warning,
        CancellationToken cancellationToken)
    {
        context.VerificationHistories.Add(new VerificationHistory
        {
            BatchId = request.BatchId,
            RequestedBy = request.RequestedBy,
            VerifiedAt = DateTime.UtcNow,
            Status = status switch
            {
                IntegrityVerificationStatus.Valid => "VALID",
                IntegrityVerificationStatus.Invalid => "INVALID",
                _ => "UNABLE_TO_VERIFY"
            },
            ScopeStartSequence = scopeStart,
            ScopeEndSequence = scopeEnd,
            ComparedCheckpointId = checkpointId,
            FailureLocation = failureLocation,
            Details = failureLocation is null
                ? details
                : $"Sequence={failureSequence?.ToString() ?? "-"};{failureLocation}:{details}"
        });
        await context.SaveChangesAsync(cancellationToken);

        return new VerifyBatchResult(
            status,
            basis,
            checkpointId,
            checkpointStatus,
            scopeStart,
            scopeEnd,
            failureSequence,
            failureLocation,
            details,
            warning);
    }
}
