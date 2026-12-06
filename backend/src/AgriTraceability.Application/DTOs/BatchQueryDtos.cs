using System.ComponentModel.DataAnnotations;

namespace AgriTraceability.Application.DTOs;

public sealed class BatchListQuery
{
    [StringLength(80)]
    public string? BatchCode { get; set; }

    [Range(1, long.MaxValue)]
    public long? ProductId { get; set; }

    [Range(1, long.MaxValue)]
    public long? CategoryId { get; set; }

    [Range(1, long.MaxValue)]
    public long? OrganizationId { get; set; }

    [StringLength(50)]
    public string? LifecycleStatus { get; set; }

    [RegularExpression("^(UNVERIFIED|VALID|INVALID|UNABLE_TO_VERIFY)$")]
    public string? VerificationStatus { get; set; }

    public DateTimeOffset? CreatedFrom { get; set; }
    public DateTimeOffset? CreatedTo { get; set; }

    [Range(1, 100000)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 25;
}

public sealed class BatchEventListQuery
{
    public DateTimeOffset? FromRecordedAt { get; set; }
    public DateTimeOffset? ToRecordedAt { get; set; }

    [Range(1, 100000)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 25;
}
