using System.ComponentModel.DataAnnotations;

namespace AgriTraceability.Application.DTOs;

public sealed class CreateQualityInspectionRequest
{
    [Required]
    [StringLength(255)]
    public string CriteriaName { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^(PENDING|PASSED|FAILED|PENDING_ACTION)$")]
    public string ResultStatus { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? ResultDescription { get; set; }

    [StringLength(1000)]
    public string? EvidenceReference { get; set; }

    [Required]
    public DateTimeOffset InspectionTime { get; set; }
}

public sealed record QualityInspectionResponse(
    string InspectionId,
    string BatchId,
    string EventId,
    string ChainSequence,
    string ResultStatus,
    DateTimeOffset InspectionTime);
