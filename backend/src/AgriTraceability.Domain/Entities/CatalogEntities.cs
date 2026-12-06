namespace AgriTraceability.Domain.Entities;

public sealed class ProductCategory
{
    public long CategoryId { get; set; }
    public string CategoryCode { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string GroupName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public short? DefaultUnitId { get; set; }
    public string Status { get; set; } = "ACTIVE";
}

public sealed class UnitOfMeasure
{
    public short UnitId { get; set; }
    public string UnitCode { get; set; } = string.Empty;
    public string UnitName { get; set; } = string.Empty;
    public byte DecimalPrecision { get; set; } = 3;
}

public sealed class Product
{
    public long ProductId { get; set; }
    public string ProductCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public long CategoryId { get; set; }
    public string? Variety { get; set; }
    public string? Description { get; set; }
    public string? OriginText { get; set; }
    public short UnitId { get; set; }
    public string Status { get; set; } = "ACTIVE";
}

public sealed class Farm
{
    public long FarmId { get; set; }
    public string FarmCode { get; set; } = string.Empty;
    public string FarmName { get; set; } = string.Empty;
    public long OrganizationId { get; set; }
    public string? AddressText { get; set; }
    public string? ProvinceOrRegion { get; set; }
    public decimal? AreaValue { get; set; }
    public short? AreaUnitId { get; set; }
    public string? Description { get; set; }
    public string Status { get; set; } = "ACTIVE";
}

public sealed class BatchCustodyBalance
{
    public long BatchCustodyBalanceId { get; set; }
    public long BatchId { get; set; }
    public long OrganizationId { get; set; }
    public decimal Quantity { get; set; }
    public decimal ReservedQuantity { get; set; }
    public decimal InProcessQuantity { get; set; }
    public short UnitId { get; set; }
    public DateTime UpdatedAt { get; set; }
}
