namespace AgriTraceability.Domain.Entities;

public sealed class TraceabilityEvent
{
    public long EventId { get; set; }
    public long BatchId { get; set; }
    public short EventTypeId { get; set; }
    public long ChainSequence { get; set; }
    public DateTime EventTime { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public DateTime RecordedAt { get; set; }
    public long ActorId { get; set; }
    public long OrganizationId { get; set; }
    public string? LocationText { get; set; }
    public string? Description { get; set; }
    public string EventData { get; set; } = "{}";
    public string PreviousHash { get; set; } = string.Empty;
    public string CurrentHash { get; set; } = string.Empty;
    public string HashAlgorithm { get; set; } = "SHA-256";
    public string SchemaVersion { get; set; } = string.Empty;
    public string CanonicalizationVersion { get; set; } = string.Empty;
    public long? TransformationId { get; set; }
    public bool IsPublic { get; set; }
}
