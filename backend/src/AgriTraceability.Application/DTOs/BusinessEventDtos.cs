using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace AgriTraceability.Application.DTOs;

public sealed class CreateBusinessEventRequest
{
    [Required]
    [StringLength(80)]
    public string EventType { get; set; } = string.Empty;

    [Required]
    public DateTimeOffset EventTime { get; set; }

    [Required]
    public JsonElement Payload { get; set; }
}

public sealed class CreateLateEventRequest
{
    [Required]
    [StringLength(80)]
    public string EventType { get; set; } = string.Empty;

    [Required]
    public DateTimeOffset EventTime { get; set; }

    [Required]
    [StringLength(2000)]
    public string LateReason { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Location { get; set; }

    [StringLength(2000)]
    public string? Description { get; set; }

    [Required]
    public JsonElement EventData { get; set; }
}

public sealed record LateEventApprovalRequest(
    [property: Required]
    [property: RegularExpression("^(APPROVE|REJECT)$")]
    string Decision,
    [property: StringLength(2000)]
    string? Reason);

public sealed record LateEventRequestResponse(
    string RequestId,
    string ApprovalStatus,
    DateTimeOffset SubmittedAt,
    string EventType,
    DateTimeOffset EventTime);

public sealed record LateEventDecisionResponse(
    string RequestId,
    string ApprovalStatus,
    string? RejectionReason,
    string? EventId,
    string? ChainSequence);
