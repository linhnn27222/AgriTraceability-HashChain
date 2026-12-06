namespace AgriTraceability.Application.DTOs;

public sealed record PublicTraceProductDto(
    string Name,
    string Category);

public sealed record PublicTraceProducerDto(
    string DisplayName);

public sealed record PublicTraceEventDto(
    string EventType,
    DateTime EventTime);

public sealed record PublicTraceVerificationDto(
    string Status,
    DateTime VerifiedAt,
    string Basis,
    string? CheckpointStatus,
    string? Warning);

public sealed record PublicTraceRecallDto(
    string Status,
    string? PublicReason,
    string? PublicInstruction,
    DateTime CreatedAt);

public sealed record PublicTraceResponse(
    string BatchCode,
    PublicTraceProductDto Product,
    PublicTraceProducerDto Producer,
    string? FarmRegion,
    IReadOnlyCollection<PublicTraceEventDto> Events,
    PublicTraceVerificationDto Verification,
    PublicTraceRecallDto? Recall);
