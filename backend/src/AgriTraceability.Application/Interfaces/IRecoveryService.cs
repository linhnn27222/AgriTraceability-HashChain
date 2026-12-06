namespace AgriTraceability.Application.Interfaces;

public sealed record BeginRecoveryRequest(
    long InitiatedBy,
    string BackupReference);

public sealed record CompleteRecoveryRequest(
    long RecoveryOperationId,
    long[] BatchIds);

public sealed record RecoveryResult(
    long RecoveryOperationId,
    string RecoveryStatus,
    string VerificationStatus,
    string? FailureReason);

public interface IRecoveryService
{
    Task<RecoveryResult> BeginAsync(
        BeginRecoveryRequest request,
        CancellationToken cancellationToken);

    Task<RecoveryResult> CompleteAsync(
        CompleteRecoveryRequest request,
        CancellationToken cancellationToken);
}
