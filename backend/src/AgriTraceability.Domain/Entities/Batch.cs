namespace AgriTraceability.Domain.Entities;

public sealed class Batch
{
    public long BatchId { get; set; }
    public string BatchCode { get; set; } = string.Empty;
    public long ProductId { get; set; }
    public long FarmId { get; set; }
    public long OrganizationId { get; set; }
    public DateTime? HarvestDate { get; set; }
    public decimal InitialQuantity { get; set; }
    public short UnitId { get; set; }
    public string LifecycleStatus { get; set; } = "PRODUCED";
    public string VerificationStatus { get; set; } = "UNVERIFIED";
    public string RecallStatus { get; set; } = "NONE";
    public long CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
