using System.Text.Json;

namespace AgriTraceability.Application.Interfaces;

public sealed record AppendEventRequest(
    long BatchId,
    long ActorId,
    long OrganizationId,
    string EventType,
    DateTimeOffset EventTime,
    JsonElement Payload,
    string SchemaVersion = "1.0",
    string? IdempotencyKey = null);

public sealed record AppendEventResult(
    long EventId,
    long ChainSequence,
    string PreviousHash,
    string CurrentHash,
    DateTimeOffset RecordedAt);

public interface IHashChainService
{
    Task<AppendEventResult> AppendAsync(
        AppendEventRequest request,
        CancellationToken cancellationToken);
}
