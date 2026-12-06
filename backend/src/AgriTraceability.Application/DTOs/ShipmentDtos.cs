using System.ComponentModel.DataAnnotations;

namespace AgriTraceability.Application.DTOs;

public sealed class CreateShipmentRequest
{
    [Required]
    [StringLength(80)]
    public string ShipmentCode { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^[1-9][0-9]*$")]
    public string CarrierOrganizationId { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string OriginLocation { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string DestinationLocation { get; set; } = string.Empty;

    [Required]
    [MinLength(1)]
    public List<CreateShipmentBatchRequest> Batches { get; set; } = new();
}

public sealed class CreateShipmentBatchRequest
{
    [Required]
    [RegularExpression("^[1-9][0-9]*$")]
    public string BatchId { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^(0|[1-9][0-9]*)(\\.[0-9]+)?$")]
    public string Quantity { get; set; } = string.Empty;

    [Range(1, short.MaxValue)]
    public short UnitId { get; set; }
}

public sealed class CreateTransportedEventRequest
{
    [Required]
    [RegularExpression("^DISPATCHED|IN_TRANSIT|ARRIVED|HANDED_OVER$")]
    public string ShipmentEventType { get; set; } = string.Empty;

    [Required]
    public DateTimeOffset EventTime { get; set; }

    public decimal? TemperatureC { get; set; }
    public decimal? HumidityPercent { get; set; }

    [StringLength(2000)]
    public string? Note { get; set; }
}

public sealed record ShipmentResponse(
    string ShipmentId,
    string ShipmentCode,
    string Status);

public sealed record TransportedEventResponse(
    string ShipmentEventId,
    string TraceabilityEventId,
    string ChainSequence);
