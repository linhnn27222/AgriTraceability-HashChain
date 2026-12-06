namespace AgriTraceability.Application.Interfaces;

public sealed record CreateCheckpointRequest(
    Guid CheckpointId,
    long BatchId,
    long ChainSequence,
    long CreatedBy);

public sealed record CreateCheckpointResult(
    Guid CheckpointId,
    long BatchId,
    long ChainSequence,
    string CheckpointHash,
    string ObjectKey,
    string MirrorStatus);

public interface ICheckpointService
{
    Task<CreateCheckpointResult> CreateAsync(
        CreateCheckpointRequest request,
        CancellationToken cancellationToken);
}
