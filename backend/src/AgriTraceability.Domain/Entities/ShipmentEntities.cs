namespace AgriTraceability.Domain.Entities;

public sealed class Shipment
{
    public long ShipmentId { get; set; }
    public string ShipmentCode { get; set; } = string.Empty;
    public long CarrierOrganizationId { get; set; }
    public string OriginLocation { get; set; } = string.Empty;
    public string DestinationLocation { get; set; } = string.Empty;
    public DateTime? StartedAt { get; set; }
    public DateTime? ArrivedAt { get; set; }
    public string Status { get; set; } = "PLANNED";
    public long CreatedBy { get; set; }
}

public sealed class ShipmentBatch
{
    public long ShipmentBatchId { get; set; }
    public long ShipmentId { get; set; }
    public long BatchId { get; set; }
    public decimal Quantity { get; set; }
    public short UnitId { get; set; }
}

public sealed class ShipmentEvent
{
    public long ShipmentEventId { get; set; }
    public long ShipmentId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public DateTime EventTime { get; set; }
    public long RecordedBy { get; set; }
    public decimal? TemperatureC { get; set; }
    public decimal? HumidityPercent { get; set; }
    public string? Note { get; set; }
    public long? TraceabilityEventId { get; set; }
}
