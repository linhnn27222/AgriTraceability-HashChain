namespace AgriTraceability.Application.Interfaces;

public interface ICheckpointStore
{
    Task<byte[]?> ReadAsync(
        string objectKey,
        CancellationToken cancellationToken);

    Task WriteAsync(
        string objectKey,
        byte[] content,
        CancellationToken cancellationToken);
}
