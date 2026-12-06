namespace AgriTraceability.Domain.Entities;

public sealed class QualityInspection
{
    public long InspectionId { get; set; }
    public long BatchId { get; set; }
    public long EventId { get; set; }
    public long InspectorUserId { get; set; }
    public DateTime InspectionTime { get; set; }
    public string CriteriaName { get; set; } = string.Empty;
    public string ResultStatus { get; set; } = string.Empty;
    public string? ResultDescription { get; set; }
    public string? EvidenceReference { get; set; }
}
