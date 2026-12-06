namespace AgriTraceability.Infrastructure.HashChain;

using System.Data;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using AgriTraceability.Application.Interfaces;
using AgriTraceability.Domain.Entities;
using AgriTraceability.Infrastructure.Persistence.Context;
using AgriTraceability.Infrastructure.Integrity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

public sealed class HashChainService(
    ApplicationDbContext context,
    IHashService hashService) : IHashChainService
{
    public async Task<AppendEventResult> AppendAsync(
        AppendEventRequest request,
        CancellationToken cancellationToken)
    {
        if (request.EventTime.UtcDateTime.Ticks % TimeSpan.TicksPerMillisecond != 0)
            throw new ArgumentException(
                "EventTime precision must not exceed milliseconds.",
                nameof(request));

        var activeTransaction = context.Database.CurrentTransaction;
        var ownsTransaction = activeTransaction is null;
        if (activeTransaction is null)
        {
            activeTransaction = await context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);
        }

        await using var ownedTransaction = ownsTransaction ? activeTransaction : null;
        await RecoveryMaintenanceLock.AcquireSharedAsync(context, cancellationToken);

        var latestRecoveryStatus = await context.RecoveryOperations
            .AsNoTracking()
            .OrderByDescending(operation => operation.RecoveryOperationId)
            .Select(operation => operation.RecoveryStatus)
            .FirstOrDefaultAsync(cancellationToken);
        if (latestRecoveryStatus is not null &&
            !string.Equals(latestRecoveryStatus, "SUCCEEDED", StringComparison.Ordinal))
            throw new InvalidOperationException(
                "Hash-chain writes are disabled until Strict Recovery succeeds.");

        IdempotencyRecord? idempotencyRecord = null;
        if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            const string operationScope = "HASH_CHAIN_APPEND_V1";
            var fingerprint = ComputeRequestFingerprint(request);
            idempotencyRecord = await context.IdempotencyRecords
                .SingleOrDefaultAsync(record =>
                    record.ActorId == request.ActorId &&
                    record.OrganizationId == request.OrganizationId &&
                    record.OperationScope == operationScope &&
                    record.IdempotencyKey == request.IdempotencyKey,
                    cancellationToken);

            if (idempotencyRecord is not null)
            {
                if (idempotencyRecord.RequestFingerprint != fingerprint)
                    throw new InvalidOperationException("409: Idempotency key reused with a different payload.");
                if (idempotencyRecord.Status == "IN_PROGRESS")
                    throw new InvalidOperationException("409: Idempotency request is already in progress.");
                if (idempotencyRecord.Status == "COMPLETED" &&
                    idempotencyRecord.ExpiresAt.HasValue &&
                    idempotencyRecord.ExpiresAt.Value > DateTime.UtcNow &&
                    idempotencyRecord.ResponseBody is not null)
                {
                    var replay = JsonSerializer.Deserialize<AppendEventResult>(
                        idempotencyRecord.ResponseBody);
                    if (replay is not null)
                    {
                        if (ownsTransaction)
                            await activeTransaction.CommitAsync(cancellationToken);
                        return replay;
                    }
                }

                idempotencyRecord.Status = "IN_PROGRESS";
                idempotencyRecord.ResponseStatusCode = null;
                idempotencyRecord.ResponseBody = null;
                idempotencyRecord.FinalizedAt = null;
                idempotencyRecord.ExpiresAt = null;
            }
            else
            {
                idempotencyRecord = new IdempotencyRecord
                {
                    ActorId = request.ActorId,
                    OrganizationId = request.OrganizationId,
                    OperationScope = operationScope,
                    IdempotencyKey = request.IdempotencyKey,
                    RequestFingerprint = fingerprint,
                    Status = "IN_PROGRESS",
                    CreatedAt = DateTime.UtcNow
                };
                context.IdempotencyRecords.Add(idempotencyRecord);
                await context.SaveChangesAsync(cancellationToken);
            }
        }

        var batch = await context.Batches
            .FromSqlInterpolated($"SELECT TOP(1) * FROM [Batch] WITH (UPDLOCK,HOLDLOCK) WHERE [BatchId]={request.BatchId}")
            .SingleOrDefaultAsync(cancellationToken);
        if (batch is null)
            throw new KeyNotFoundException("Batch not found.");
        if (batch.OrganizationId != request.OrganizationId)
        {
            if (request.EventType is "RECEIVED" or "TRANSFER_CONFIRMED")
            {
                if (!request.Payload.TryGetProperty("TransferRequestId", out var requestIdElement) ||
                    !request.Payload.TryGetProperty("TransferLineId", out var lineIdElement) ||
                    requestIdElement.ValueKind != JsonValueKind.String ||
                    lineIdElement.ValueKind != JsonValueKind.String ||
                    !long.TryParse(requestIdElement.GetString(), NumberStyles.None, CultureInfo.InvariantCulture, out var transferRequestId) ||
                    !long.TryParse(lineIdElement.GetString(), NumberStyles.None, CultureInfo.InvariantCulture, out var transferLineId))
                    throw new UnauthorizedAccessException("Transfer event Payload does not identify a valid Transfer.");

                var validTransferRelation = await (
                    from transferRequest in context.TransferRequests.AsNoTracking()
                    join line in context.TransferLines.AsNoTracking()
                        on transferRequest.TransferRequestId equals line.TransferRequestId
                    where transferRequest.TransferRequestId == transferRequestId &&
                          line.TransferLineId == transferLineId &&
                          line.BatchId == request.BatchId &&
                          transferRequest.ReceiverOrganizationId == request.OrganizationId
                    select line.TransferLineId)
                    .AnyAsync(cancellationToken);
                if (!validTransferRelation)
                    throw new UnauthorizedAccessException("Organization scope does not own the Transfer receipt.");
            }
            else
            {
                throw new UnauthorizedAccessException("Organization scope does not own the Batch.");
            }
        }

        var actorExists = await context.UserAccounts.AsNoTracking()
            .AnyAsync(user => user.UserId == request.ActorId && user.Status == "ACTIVE", cancellationToken);
        if (!actorExists)
            throw new UnauthorizedAccessException("Actor is not active.");

        var organizationMemberExists = await context.OrganizationMembers.AsNoTracking()
            .AnyAsync(member =>
                member.UserId == request.ActorId &&
                member.OrganizationId == request.OrganizationId &&
                member.MemberStatus == "ACTIVE",
                cancellationToken);
        if (!organizationMemberExists)
            throw new UnauthorizedAccessException("Actor is not active in the Organization.");

        var eventType = await context.EventTypeConfigs.AsNoTracking()
            .SingleOrDefaultAsync(type =>
                type.EventTypeCode == request.EventType &&
                type.IsActive,
                cancellationToken);
        if (eventType is null)
            throw new ArgumentException("Unsupported or inactive EventType.", nameof(request));

        var events = await context.TraceabilityEvents
            .AsNoTracking()
            .Where(item => item.BatchId == request.BatchId)
            .OrderBy(item => item.ChainSequence)
            .ToListAsync(cancellationToken);

        long sequence;
        string previousHash;
        if (events.Count == 0)
        {
            if (request.EventType != "BATCH_CREATED")
                throw new InvalidOperationException("The first event for a Batch must be BATCH_CREATED.");
            sequence = 1;
            previousHash = "GENESIS";
        }
        else
        {
            if (request.EventType == "BATCH_CREATED")
                throw new InvalidOperationException("BATCH_CREATED can only be used for genesis.");

            var expectedSequence = events[^1].ChainSequence + 1;
            sequence = expectedSequence;
            previousHash = events[^1].CurrentHash;
        }

        var now = DateTimeOffset.UtcNow;
        var recordedAt = DateTimeOffset.FromUnixTimeMilliseconds(now.ToUnixTimeMilliseconds());
        var eventId = await GetNextEventIdAsync(cancellationToken);

        var payloadDocument = JsonDocument.Parse(request.Payload.GetRawText());
        var payload = payloadDocument.RootElement.Clone();
        payloadDocument.Dispose();

        var envelope = new EventEnvelope(
            request.SchemaVersion,
            eventId.ToString(CultureInfo.InvariantCulture),
            request.BatchId.ToString(CultureInfo.InvariantCulture),
            request.EventType,
            request.OrganizationId.ToString(CultureInfo.InvariantCulture),
            request.ActorId.ToString(CultureInfo.InvariantCulture),
            request.EventTime.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture),
            recordedAt.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture),
            sequence.ToString(CultureInfo.InvariantCulture),
            previousHash,
            payload);

        var currentHash = hashService.ComputeHash(envelope);
        var canonicalPayload = hashService.Canonicalize(new EventEnvelope(
            envelope.SchemaVersion,
            envelope.EventId,
            envelope.BatchId,
            envelope.EventType,
            envelope.OrganizationId,
            envelope.ActorId,
            envelope.EventTime,
            envelope.RecordedAt,
            envelope.ChainSequence,
            envelope.PreviousHash,
            envelope.Payload));

        await InsertEventAsync(
            eventId,
            request,
            eventType.EventTypeId,
            sequence,
            previousHash,
            currentHash,
            canonicalPayload,
            recordedAt,
            cancellationToken);

        context.AuditLogs.Add(new AuditLog
        {
            UserId = request.ActorId,
            OrganizationId = request.OrganizationId,
            ActionCode = "TRACEABILITY_EVENT_APPEND",
            EntityName = "TraceabilityEvent",
            EntityId = eventId.ToString(CultureInfo.InvariantCulture),
            ActionTime = recordedAt.UtcDateTime,
            Details = $"BatchId={request.BatchId};ChainSequence={sequence}"
        });
        await context.SaveChangesAsync(cancellationToken);

        var result = new AppendEventResult(
            eventId,
            sequence,
            previousHash,
            currentHash,
            recordedAt);

        if (idempotencyRecord is not null)
        {
            idempotencyRecord.Status = "COMPLETED";
            idempotencyRecord.ResponseStatusCode = 201;
            idempotencyRecord.ResponseBody = JsonSerializer.Serialize(result);
            idempotencyRecord.FinalizedAt = recordedAt.UtcDateTime;
            idempotencyRecord.ExpiresAt = recordedAt.UtcDateTime.AddDays(30);
            await context.SaveChangesAsync(cancellationToken);
        }

        if (ownsTransaction)
            await activeTransaction.CommitAsync(cancellationToken);
        return result;
    }

    private async Task<long> GetNextEventIdAsync(CancellationToken cancellationToken)
    {
        var connection = context.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = @"
            SET XACT_ABORT ON;
            SELECT COALESCE(MAX([EventId]), 0) + 1
            FROM [dbo].[TraceabilityEvent] WITH (UPDLOCK, HOLDLOCK);
        ";
        command.Transaction = context.Database.CurrentTransaction?.GetDbTransaction();

        var value = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt64(value, CultureInfo.InvariantCulture);
    }

    private async Task InsertEventAsync(
        long eventId,
        AppendEventRequest request,
        short eventTypeId,
        long sequence,
        string previousHash,
        string currentHash,
        string canonicalEnvelopeJson,
        DateTimeOffset recordedAt,
        CancellationToken cancellationToken)
    {
        await context.Database.ExecuteSqlRawAsync(
            "SET IDENTITY_INSERT [dbo].[TraceabilityEvent] ON;",
            cancellationToken);

        var payload = JsonDocument.Parse(canonicalEnvelopeJson).RootElement
            .GetProperty("Payload").GetRawText();
        string locationValue = string.Empty;
        string descriptionValue = string.Empty;
        long transformationValue = 0;
        if (request.Payload.TryGetProperty("LocationText", out var location) &&
            location.ValueKind != JsonValueKind.Null)
            locationValue = location.GetString() ?? string.Empty;
        if (request.Payload.TryGetProperty("Description", out var description) &&
            description.ValueKind != JsonValueKind.Null)
            descriptionValue = description.GetString() ?? string.Empty;
        if (request.Payload.TryGetProperty("TransformationId", out var transformationId) &&
            transformationId.ValueKind != JsonValueKind.Null)
            transformationValue = ParseNullableLong(transformationId) ?? 0;

        try
        {
            await context.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO [dbo].[TraceabilityEvent]
                    ([EventId],[BatchId],[EventTypeId],[ChainSequence],[EventTime],[SubmittedAt],[RecordedAt],
                     [ActorId],[OrganizationId],[LocationText],[Description],[EventData],[PreviousHash],
                     [CurrentHash],[HashAlgorithm],[SchemaVersion],[CanonicalizationVersion],[TransformationId],[IsPublic])
                VALUES
                    ({0},{1},{2},{3},{4},NULL,{5},{6},{7},NULLIF({8},''),NULLIF({9},''),{10},{11},{12},'SHA-256',{13},{14},NULLIF({15},0),{16});
                """,
                parameters:
                [
                    eventId,
                    request.BatchId,
                    eventTypeId,
                    sequence,
                    request.EventTime.UtcDateTime,
                    recordedAt.UtcDateTime,
                    request.ActorId,
                    request.OrganizationId,
                    locationValue,
                    descriptionValue,
                    payload,
                    previousHash,
                    currentHash,
                    request.SchemaVersion,
                    "1.0",
                    transformationValue,
                    request.Payload.TryGetProperty("IsPublic", out var isPublic)
                        && isPublic.ValueKind == JsonValueKind.True
                ],
                cancellationToken);
        }
        finally
        {
            await context.Database.ExecuteSqlRawAsync(
                "SET IDENTITY_INSERT [dbo].[TraceabilityEvent] OFF;",
                cancellationToken);
        }
    }

    private static long? ParseNullableLong(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.String &&
            long.TryParse(element.GetString(), NumberStyles.None, CultureInfo.InvariantCulture, out var value))
            return value;
        throw new ArgumentException("TransformationId must be a BIGINT string.");
    }

    private string ComputeRequestFingerprint(AppendEventRequest request)
    {
        var canonicalInput = hashService.Canonicalize(new EventEnvelope(
            request.SchemaVersion,
            "1",
            request.BatchId.ToString(CultureInfo.InvariantCulture),
            request.EventType,
            request.OrganizationId.ToString(CultureInfo.InvariantCulture),
            request.ActorId.ToString(CultureInfo.InvariantCulture),
            request.EventTime.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture),
            "1970-01-01T00:00:00.000Z",
            "1",
            "GENESIS",
            request.Payload));
        return Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(canonicalInput)))
            .ToLowerInvariant();
    }
}
