namespace AgriTraceability.Domain.Entities;

public sealed class Recall
{
    public long RecallId { get; set; }
    public long RecallScopeId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? PublicReason { get; set; }
    public string Status { get; set; } = "OPEN";
    public long CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? PublicInstruction { get; set; }
    public long? ApprovedBy { get; set; }
    public DateTime? ApprovedAt { get; set; }
}
