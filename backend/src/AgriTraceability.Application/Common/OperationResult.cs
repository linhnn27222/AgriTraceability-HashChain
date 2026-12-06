namespace AgriTraceability.Application.Common;

public enum OperationStatus
{
    Success,
    Forbidden,
    NotFound,
    InvalidInput,
    Conflict,
    ServiceUnavailable
}

public sealed record OperationResult<T>(
    OperationStatus Status,
    T? Value);
