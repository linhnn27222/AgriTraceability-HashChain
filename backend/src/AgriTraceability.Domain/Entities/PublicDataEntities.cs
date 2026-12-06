namespace AgriTraceability.Domain.Entities;

public sealed class BatchQR
{
    public long QRId { get; set; }
    public long BatchId { get; set; }
    public string QRCodeValue { get; set; } = string.Empty;
    public string PublicPath { get; set; } = string.Empty;
    public string Status { get; set; } = "ACTIVE";
    public DateTime CreatedAt { get; set; }
}

public sealed class PublicDataConfig
{
    public long PublicDataConfigId { get; set; }
    public string FieldKey { get; set; } = string.Empty;
    public string FieldName { get; set; } = string.Empty;
    public bool IsPublicByDefault { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class BatchPublicField
{
    public long BatchPublicFieldId { get; set; }
    public long BatchId { get; set; }
    public long PublicDataConfigId { get; set; }
    public bool IsPublic { get; set; }
    public long? ApprovedBy { get; set; }
    public DateTime? ApprovedAt { get; set; }
}
