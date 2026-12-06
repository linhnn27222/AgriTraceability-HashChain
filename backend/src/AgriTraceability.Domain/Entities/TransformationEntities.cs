namespace AgriTraceability.Domain.Entities;

public sealed class TransformationActivity
{
    public long TransformationId { get; set; }
    public long OrganizationId { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? Description { get; set; }
    public decimal? LossQuantity { get; set; }
    public decimal? ByProductQuantity { get; set; }
    public decimal? SupplementaryQuantity { get; set; }
    public short? UnitId { get; set; }
    public string Status { get; set; } = "RECORDED";
}

public sealed class TransformationInput
{
    public long TransformationInputId { get; set; }
    public long TransformationId { get; set; }
    public long BatchId { get; set; }
    public decimal UsedQuantity { get; set; }
    public short UnitId { get; set; }
}

public sealed class TransformationOutput
{
    public long TransformationOutputId { get; set; }
    public long TransformationId { get; set; }
    public long BatchId { get; set; }
    public decimal ProducedQuantity { get; set; }
    public short UnitId { get; set; }
    public string OutputType { get; set; } = "FINISHED_GOOD";
    public long BatchCreatedEventId { get; set; }
    public long? ProcessedEventId { get; set; }
}

public sealed class TransformationAllocation
{
    public long AllocationId { get; set; }
    public long TransformationInputId { get; set; }
    public long TransformationOutputId { get; set; }
    public decimal AllocatedQuantity { get; set; }
    public short UnitId { get; set; }
    public string? AllocationMethod { get; set; }
}
