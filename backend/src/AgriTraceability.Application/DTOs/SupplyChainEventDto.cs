using System.Text.Json;

namespace AgriTraceability.Application.DTOs;

public sealed record SupplyChainEventDto(
    long EventId,
    long BatchId,
    string EventType,
    long ChainSequence,
    DateTime EventTime,
    DateTime RecordedAt,
    long ActorId,
    long OrganizationId,
    string? Location,
    string? Description,
    JsonElement EventData,
    string PreviousHash,
    string CurrentHash,
    string SchemaVersion,
    string CanonicalizationVersion,
    long? TransformationId);
