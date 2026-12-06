namespace AgriTraceability.Domain.Entities;

public sealed class RecallScope
{
    public long RecallScopeId { get; set; }
    public string ScopeName { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public sealed class RecallBatch
{
    public long RecallBatchId { get; set; }
    public long RecallId { get; set; }
    public long BatchId { get; set; }
    public string Status { get; set; } = "PENDING";
    public decimal? RecalledQuantity { get; set; }
    public short? UnitId { get; set; }
}

public sealed class RecallOrganizationStatus
{
    public long RecallOrganizationStatusId { get; set; }
    public long RecallId { get; set; }
    public long OrganizationId { get; set; }
    public long BatchId { get; set; }
    public string Status { get; set; } = "PENDING";
    public decimal? StoppedQuantity { get; set; }
    public decimal? RecalledQuantity { get; set; }
    public decimal? UndeterminedQuantity { get; set; }
    public short? UnitId { get; set; }
    public long UpdatedBy { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class Notification
{
    public long NotificationId { get; set; }
    public long RecallId { get; set; }
    public long BatchId { get; set; }
    public string NotificationType { get; set; } = "RECALL";
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? Instruction { get; set; }
    public DateTime CreatedAt { get; set; }
    public string DeliveryStatus { get; set; } = "PERSISTED";
}

public sealed class NotificationRecipient
{
    public long NotificationRecipientId { get; set; }
    public long NotificationId { get; set; }
    public long? UserId { get; set; }
    public long? OrganizationId { get; set; }
    public DateTime? ReadAt { get; set; }
    public string ProcessedStatus { get; set; } = "UNREAD";
    public DateTime? ProcessedAt { get; set; }
    public long? ProcessedBy { get; set; }
}
