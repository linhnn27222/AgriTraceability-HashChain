using System.ComponentModel.DataAnnotations;

namespace AgriTraceability.Application.DTOs;

public sealed class CreateTransferRequest
{
    [Required]
    [RegularExpression("^[1-9][0-9]*$")]
    public string ReceiverOrganizationId { get; set; } = string.Empty;

    [Required]
    public DateTimeOffset TransferTime { get; set; }

    [StringLength(500)]
    public string? Location { get; set; }

    [StringLength(2000)]
    public string? Note { get; set; }

    [Required]
    [MinLength(1)]
    public List<CreateTransferLineRequest> Lines { get; set; } = new();
}

public sealed class CreateTransferLineRequest
{
    [Required]
    [RegularExpression("^[1-9][0-9]*$")]
    public string BatchId { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^(0|[1-9][0-9]*)(\\.[0-9]+)?$")]
    public string TransferredQuantity { get; set; } = string.Empty;

    [Range(1, short.MaxValue)]
    public short UnitId { get; set; }
}

public sealed class CreateTransferReceiptRequest
{
    [Required]
    [RegularExpression("^([0-9]+(?:\\.[0-9]+)?)$")]
    public string AcceptedQuantity { get; set; } = "0";

    [Required]
    [RegularExpression("^([0-9]+(?:\\.[0-9]+)?)$")]
    public string RejectedQuantity { get; set; } = "0";

    [Range(1, short.MaxValue)]
    public short UnitId { get; set; }

    [StringLength(1000)]
    public string? Reason { get; set; }

    [Required]
    public DateTimeOffset EventTime { get; set; }
}

public sealed record TransferLineResponse(
    string TransferLineId,
    string BatchId,
    string TransferredQuantity,
    short UnitId,
    string Status,
    string TransferCreatedEventId);

public sealed record TransferCreationResponse(
    string TransferRequestId,
    string SenderOrganizationId,
    string ReceiverOrganizationId,
    DateTimeOffset TransferTime,
    IReadOnlyCollection<TransferLineResponse> Lines);

public sealed record TransferReceiptResponse(
    string ReceiptId,
    string TransferRequestId,
    string TransferLineId,
    string BatchId,
    string AcceptedQuantity,
    string RejectedQuantity,
    string AcceptedTotal,
    string RejectedTotal,
    string RemainingQuantity,
    short UnitId,
    string LineStatus,
    string ReceivedEventId,
    string? TransferConfirmedEventId);
