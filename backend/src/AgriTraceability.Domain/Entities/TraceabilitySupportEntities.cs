namespace AgriTraceability.Domain.Entities;

public sealed class EventTypeConfig
{
    public short EventTypeId { get; set; }
    public string EventTypeCode { get; set; } = string.Empty;
    public string EventName { get; set; } = string.Empty;
    public string DefaultSchemaVersion { get; set; } = "1.0";
    public bool IsActive { get; set; } = true;
}

public sealed class EventCorrection
{
    public long CorrectionId { get; set; }
    public long OriginalEventId { get; set; }
    public long? PriorCorrectionEventId { get; set; }
    public long CorrectionEventId { get; set; }
    public long CorrectionRequestId { get; set; }
}

public sealed class CorrectionRequest
{
    public long CorrectionRequestId { get; set; }
    public long OriginalEventId { get; set; }
    public long? PriorCorrectionEventId { get; set; }
    public long RequestedBy { get; set; }
    public DateTime RequestedAt { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string OldValuesJson { get; set; } = string.Empty;
    public string ProposedValuesJson { get; set; } = string.Empty;
    public string Status { get; set; } = "PENDING";
    public long? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? DecisionResult { get; set; }
    public string? DecisionOperation { get; set; }
    public string? RejectionReason { get; set; }
    public string? ApprovalIdempotencyKey { get; set; }
    public long? CorrectionEventId { get; set; }
}

public sealed class LateEventRequest
{
    public long LateEventRequestId { get; set; }
    public long BatchId { get; set; }
    public short EventTypeId { get; set; }
    public DateTime EventTime { get; set; }
    public DateTime SubmittedAt { get; set; }
    public long SubmittedBy { get; set; }
    public long OrganizationId { get; set; }
    public string? LocationText { get; set; }
    public string? Description { get; set; }
    public string EventData { get; set; } = "{}";
    public string LateReason { get; set; } = string.Empty;
    public string ApprovalStatus { get; set; } = "PENDING";
    public long? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? RejectionReason { get; set; }
    public long? ApprovedEventId { get; set; }
    public string? DecisionOperation { get; set; }
    public string? ApprovalIdempotencyKey { get; set; }
}

public sealed class TransferRequest
{
    public long TransferRequestId { get; set; }
    public long SenderOrganizationId { get; set; }
    public long ReceiverOrganizationId { get; set; }
    public long CreatedBy { get; set; }
    public DateTime TransferTime { get; set; }
    public string? LocationText { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class TransferLine
{
    public long TransferLineId { get; set; }
    public long TransferRequestId { get; set; }
    public long BatchId { get; set; }
    public decimal TransferredQuantity { get; set; }
    public short UnitId { get; set; }
    public string Status { get; set; } = "PENDING";
    public DateTime ExpiresAt { get; set; }
    public long TransferCreatedEventId { get; set; }
    public long? TransferConfirmedEventId { get; set; }
}

public sealed class TransferReservation
{
    public long TransferReservationId { get; set; }
    public long TransferLineId { get; set; }
    public long BatchId { get; set; }
    public long SenderOrganizationId { get; set; }
    public decimal ReservedQuantity { get; set; }
    public decimal RemainingReservedQuantity { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public string Status { get; set; } = "ACTIVE";
    public DateTime? FinalizedAt { get; set; }
    public string? FinalizationReason { get; set; }
    public long? UpdatedBy { get; set; }
}

public sealed class TransferReceipt
{
    public long TransferReceiptId { get; set; }
    public long TransferLineId { get; set; }
    public long TransferReservationId { get; set; }
    public long BatchId { get; set; }
    public decimal AcceptedQuantity { get; set; }
    public decimal RejectedQuantity { get; set; }
    public short UnitId { get; set; }
    public string? Reason { get; set; }
    public long RecordedBy { get; set; }
    public DateTime RecordedAt { get; set; }
    public long EventId { get; set; }
}
