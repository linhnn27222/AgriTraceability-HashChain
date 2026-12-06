using System.ComponentModel.DataAnnotations;

namespace AgriTraceability.Application.DTOs;

public sealed class CreateRecallRequest
{
    [Required]
    [RegularExpression("^[1-9][0-9]*$")]
    public string BatchId { get; set; } = string.Empty;

    [Required]
    [StringLength(2000)]
    public string Reason { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? PublicReason { get; set; }

    [StringLength(2000)]
    public string? PublicInstruction { get; set; }
}

public sealed record RecallCreationResponse(
    string RecallId,
    string BatchId,
    string EventId,
    string ChainSequence,
    string Status,
    string? PublicReason,
    string? PublicInstruction);
