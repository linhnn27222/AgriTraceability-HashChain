using AgriTraceability.Application.Interfaces;
using Microsoft.Extensions.Options;
using Minio;
using Minio.DataModel.Args;
using Minio.Exceptions;

namespace AgriTraceability.Infrastructure.Integrity;

public sealed class MinioCheckpointOptions
{
    public const string SectionName = "Minio";
    public string Endpoint { get; set; } = string.Empty;
    public string Bucket { get; set; } = string.Empty;
    public string AccessKey { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
    public bool UseSsl { get; set; }
}

public sealed class MinioCheckpointStore(
    IOptions<MinioCheckpointOptions> options) : ICheckpointStore
{
    public async Task<byte[]?> ReadAsync(
        string objectKey,
        CancellationToken cancellationToken)
    {
        var config = options.Value;
        if (string.IsNullOrWhiteSpace(config.Endpoint) ||
            string.IsNullOrWhiteSpace(config.Bucket) ||
            string.IsNullOrWhiteSpace(config.AccessKey) ||
            string.IsNullOrWhiteSpace(config.SecretKey))
            throw new CheckpointStoreNotConfiguredException(
                "MinIO Checkpoint Store is not configured.");

        var client = CreateClient(config);
        await EnsureBucketExistsAsync(client, config.Bucket, cancellationToken);
        using var stream = new MemoryStream();
        try
        {
            await client.GetObjectAsync(
                new GetObjectArgs()
                    .WithBucket(config.Bucket)
                    .WithObject(objectKey)
                    .WithCallbackStream(dataStream =>
                    {
                        dataStream.CopyTo(stream);
                    }),
                cancellationToken);
            return stream.ToArray();
        }
        catch (ObjectNotFoundException)
        {
            return null;
        }
    }

    public async Task WriteAsync(
        string objectKey,
        byte[] content,
        CancellationToken cancellationToken)
    {
        var config = options.Value;
        if (string.IsNullOrWhiteSpace(config.Endpoint) ||
            string.IsNullOrWhiteSpace(config.Bucket) ||
            string.IsNullOrWhiteSpace(config.AccessKey) ||
            string.IsNullOrWhiteSpace(config.SecretKey))
            throw new CheckpointStoreNotConfiguredException(
                "MinIO Checkpoint Store is not configured.");

        var client = CreateClient(config);
        await EnsureBucketExistsAsync(client, config.Bucket, cancellationToken);
        using var stream = new MemoryStream(content, writable: false);
        await client.PutObjectAsync(
            new PutObjectArgs()
                .WithBucket(config.Bucket)
                .WithObject(objectKey)
                .WithStreamData(stream)
                .WithObjectSize(content.Length)
                .WithContentType("application/json"),
            cancellationToken);
    }

    private static IMinioClient CreateClient(MinioCheckpointOptions config) =>
        new MinioClient()
            .WithEndpoint(config.Endpoint)
            .WithCredentials(config.AccessKey, config.SecretKey)
            .WithSSL(config.UseSsl)
            .Build();

    private static async Task EnsureBucketExistsAsync(
        IMinioClient client,
        string bucket,
        CancellationToken cancellationToken)
    {
        var exists = await client.BucketExistsAsync(
            new BucketExistsArgs().WithBucket(bucket),
            cancellationToken);
        if (!exists)
            throw new CheckpointBucketMissingException(bucket);
    }
}

public sealed class CheckpointStoreNotConfiguredException(string message)
    : InvalidOperationException(message)
{
}

public sealed class CheckpointBucketMissingException(string bucket)
    : InvalidOperationException($"Configured MinIO checkpoint bucket '{bucket}' does not exist.");
