namespace AgriTraceability.Application.Interfaces;

public enum IntegrityVerificationStatus
{
    Valid,
    Invalid,
    UnableToVerify
}

public sealed record VerifyBatchRequest(
    long BatchId,
    long? RequestedBy,
    long? FromSequence,
    long? ToSequence,
    bool CheckpointRequired);

public sealed record VerifyBatchResult(
    IntegrityVerificationStatus Status,
    string Basis,
    Guid? CheckpointId,
    string? CheckpointStatus,
    long ScopeStartSequence,
    long ScopeEndSequence,
    long? FailureSequence,
    string? FailureLocation,
    string? Details,
    string? Warning);

public interface IIntegrityVerificationService
{
    Task<VerifyBatchResult> VerifyAsync(
        VerifyBatchRequest request,
        CancellationToken cancellationToken);
}
