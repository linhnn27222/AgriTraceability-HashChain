using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AgriTraceability.Application.DTOs;

public sealed class CreateBatchRequest
{
    [JsonRequired]
    [RegularExpression("^[1-9][0-9]*$")]
    public string ProductId { get; set; } = string.Empty;

    [JsonRequired]
    [RegularExpression("^[1-9][0-9]*$")]
    public string FarmId { get; set; } = string.Empty;

    [JsonRequired]
    [RegularExpression("^[1-9][0-9]*$")]
    public string OrganizationId { get; set; } = string.Empty;

    [JsonRequired]
    [RegularExpression("^(0|[1-9][0-9]*)(\\.[0-9]+)?$")]
    public string InitialQuantity { get; set; } = string.Empty;

    [JsonRequired]
    [Range(1, short.MaxValue)]
    public short UnitId { get; set; }

    [JsonRequired]
    public DateTimeOffset? HarvestDate { get; set; }
}

public sealed record BatchCreationResponse(
    string BatchId,
    string BatchCode,
    string LifecycleStatus,
    string VerificationStatus,
    BatchCreatedEventResponse FirstEvent,
    BatchQrResponse Qr);

public sealed record BatchCreatedEventResponse(
    string EventId,
    string EventType,
    string ChainSequence,
    string PreviousHash,
    string CurrentHash,
    DateTimeOffset EventTime,
    DateTimeOffset RecordedAt);

public sealed record BatchQrResponse(
    string QrId,
    string PublicUrl,
    string Status);

public sealed record BatchQrOperationResult(
    BatchQrResponse Qr,
    bool Created);
