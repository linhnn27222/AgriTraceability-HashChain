using System.Text.Json;

namespace AgriTraceability.Application.Interfaces;

public interface IHashService
{
    string Canonicalize(EventEnvelope envelope);
    string ComputeHash(EventEnvelope envelope);
}

public sealed record EventEnvelope(
    string SchemaVersion,
    string EventId,
    string BatchId,
    string EventType,
    string OrganizationId,
    string ActorId,
    string EventTime,
    string RecordedAt,
    string ChainSequence,
    string PreviousHash,
    JsonElement Payload);
