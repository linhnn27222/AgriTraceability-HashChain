using System.ComponentModel.DataAnnotations;

namespace AgriTraceability.Application.DTOs;

public sealed record CatalogPage<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record CatalogResult<T>(
    CatalogOperationStatus Status,
    T? Value,
    string? ErrorCode = null);

public enum CatalogOperationStatus
{
    Success,
    Forbidden,
    NotFound,
    Conflict,
    InvalidReference
}

public sealed record ProductCategoryDto(
    long CategoryId,
    string CategoryCode,
    string CategoryName,
    string GroupName,
    string? Description,
    short? DefaultUnitId,
    string? DefaultUnitCode,
    string Status);

public sealed record ProductDto(
    long ProductId,
    string ProductCode,
    string ProductName,
    long CategoryId,
    string CategoryName,
    string? Variety,
    string? Description,
    string? OriginText,
    short UnitId,
    string UnitCode,
    string Status);

public sealed class CatalogListQuery
{
    [StringLength(255)]
    public string? Search { get; set; }

    [RegularExpression("^(ACTIVE|INACTIVE)$")]
    public string? Status { get; set; }

    [Range(1, 100000)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 25;
}

public sealed class CreateProductCategoryRequest
{
    [Required]
    [StringLength(50, MinimumLength = 1)]
    public string CategoryCode { get; set; } = string.Empty;

    [Required]
    [StringLength(255, MinimumLength = 1)]
    public string CategoryName { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string GroupName { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Range(1, short.MaxValue)]
    public short? DefaultUnitId { get; set; }
}

public sealed class UpdateProductCategoryRequest
{
    [Required]
    [StringLength(50, MinimumLength = 1)]
    public string CategoryCode { get; set; } = string.Empty;

    [Required]
    [StringLength(255, MinimumLength = 1)]
    public string CategoryName { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string GroupName { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Range(1, short.MaxValue)]
    public short? DefaultUnitId { get; set; }

    [Required]
    [RegularExpression("^(ACTIVE|INACTIVE)$")]
    public string Status { get; set; } = "ACTIVE";
}

public sealed class CreateProductRequest
{
    [Required]
    [StringLength(50, MinimumLength = 1)]
    public string ProductCode { get; set; } = string.Empty;

    [Required]
    [StringLength(255, MinimumLength = 1)]
    public string ProductName { get; set; } = string.Empty;

    [Range(1, long.MaxValue)]
    public long CategoryId { get; set; }

    [StringLength(255)]
    public string? Variety { get; set; }

    [StringLength(2000)]
    public string? Description { get; set; }

    [StringLength(255)]
    public string? OriginText { get; set; }

    [Range(1, short.MaxValue)]
    public short UnitId { get; set; }
}

public sealed class UpdateProductRequest
{
    [Required]
    [StringLength(50, MinimumLength = 1)]
    public string ProductCode { get; set; } = string.Empty;

    [Required]
    [StringLength(255, MinimumLength = 1)]
    public string ProductName { get; set; } = string.Empty;

    [Range(1, long.MaxValue)]
    public long CategoryId { get; set; }

    [StringLength(255)]
    public string? Variety { get; set; }

    [StringLength(2000)]
    public string? Description { get; set; }

    [StringLength(255)]
    public string? OriginText { get; set; }

    [Range(1, short.MaxValue)]
    public short UnitId { get; set; }

    [Required]
    [RegularExpression("^(ACTIVE|INACTIVE)$")]
    public string Status { get; set; } = "ACTIVE";
}
