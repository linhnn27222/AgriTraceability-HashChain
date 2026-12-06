namespace AgriTraceability.Domain.Entities;

public sealed class CheckpointMirror
{
    public Guid CheckpointId { get; set; }
    public long BatchId { get; set; }
    public long ChainSequence { get; set; }
    public string CheckpointHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public long CreatedBy { get; set; }
    public string VerificationStatus { get; set; } = "VALID";
    public string ObjectKey { get; set; } = string.Empty;
    public string MirrorStatus { get; set; } = "SYNCED";
}

public sealed class VerificationHistory
{
    public long VerificationId { get; set; }
    public long BatchId { get; set; }
    public long? RequestedBy { get; set; }
    public DateTime VerifiedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public long ScopeStartSequence { get; set; } = 1;
    public long ScopeEndSequence { get; set; }
    public Guid? ComparedCheckpointId { get; set; }
    public string? FailureLocation { get; set; }
    public string? Details { get; set; }
}

public sealed class RecoveryOperation
{
    public long RecoveryOperationId { get; set; }
    public string BackupReference { get; set; } = string.Empty;
    public long InitiatedBy { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string RecoveryStatus { get; set; } = "STARTED";
    public string? VerificationStatus { get; set; }
    public Guid? ComparedCheckpointId { get; set; }
    public string? VerificationDetails { get; set; }
    public string? FailureReason { get; set; }
}

public sealed class AuditLog
{
    public long AuditLogId { get; set; }
    public long? UserId { get; set; }
    public long? OrganizationId { get; set; }
    public string ActionCode { get; set; } = string.Empty;
    public string? EntityName { get; set; }
    public string? EntityId { get; set; }
    public DateTime ActionTime { get; set; }
    public string? IpAddress { get; set; }
    public string? Details { get; set; }
}

public sealed class IdempotencyRecord
{
    public long IdempotencyRecordId { get; set; }
    public long ActorId { get; set; }
    public long OrganizationId { get; set; }
    public string OperationScope { get; set; } = string.Empty;
    public string IdempotencyKey { get; set; } = string.Empty;
    public string RequestFingerprint { get; set; } = string.Empty;
    public string Status { get; set; } = "IN_PROGRESS";
    public short? ResponseStatusCode { get; set; }
    public string? ResponseBody { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? FinalizedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
}
