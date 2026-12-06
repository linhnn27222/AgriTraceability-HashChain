using System.Text;
using System.Text.Json;
using System.Globalization;
using AgriTraceability.Application.Interfaces;
using AgriTraceability.Domain.Entities;
using AgriTraceability.Infrastructure.HashChain;
using AgriTraceability.Infrastructure.Integrity;
using AgriTraceability.Infrastructure.Persistence.Context;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Minio;
using Minio.DataModel.Args;

namespace AgriTraceability.IntegrationTests;

[Collection(SqlServerTestCollection.Name)]
public sealed class MinioCheckpointIntegrationTests
{
    [MinioFact]
    public async Task Checkpoint_creation_writes_authoritative_object_and_sql_mirror()
    {
        await using var scenario = await CreateScenarioAsync();

        var result = await scenario.CheckpointService.CreateAsync(
            scenario.Request,
            CancellationToken.None);
        var objectContent = await scenario.Store.ReadAsync(
            result.ObjectKey,
            CancellationToken.None);

        Assert.NotNull(objectContent);
        Assert.Equal(result.CheckpointHash, ReadCheckpointHash(objectContent));
        Assert.Equal("SYNCED", result.MirrorStatus);
        Assert.True(await scenario.Context.CheckpointMirrors
            .AnyAsync(item => item.CheckpointId == result.CheckpointId));
    }

    [MinioFact]
    public async Task Checkpoint_read_back_matches_content_and_verifies_hash()
    {
        await using var scenario = await CreateScenarioAsync();

        var created = await scenario.CheckpointService.CreateAsync(
            scenario.Request,
            CancellationToken.None);
        var readBack = await scenario.Store.ReadAsync(created.ObjectKey, CancellationToken.None);
        var verification = await scenario.VerificationService.VerifyAsync(
            new VerifyBatchRequest(
                scenario.BatchId,
                scenario.ActorId,
                null,
                null,
                true),
            CancellationToken.None);

        Assert.NotNull(readBack);
        Assert.Equal(
            Encoding.UTF8.GetString(SerializeCheckpoint(created.CheckpointHash, created.ChainSequence)),
            Encoding.UTF8.GetString(readBack));
        Assert.Equal(IntegrityVerificationStatus.Valid, verification.Status);
        Assert.Equal("VALID", verification.CheckpointStatus);
    }

    [MinioFact]
    public async Task Strict_recovery_verifies_older_checkpoint_and_reopens_chain_writes()
    {
        await using var scenario = await CreateScenarioAsync();
        await scenario.CheckpointService.CreateAsync(scenario.Request, CancellationToken.None);

        using var followUpPayload = JsonDocument.Parse(
            """{"InspectionId":"after-checkpoint","ResultStatus":"PASSED"}""");
        await new HashChainService(scenario.Context, new Sha256HashService()).AppendAsync(
            new AppendEventRequest(
                scenario.BatchId,
                scenario.ActorId,
                scenario.OrganizationId,
                "QUALITY_CHECKED",
                DateTimeOffset.FromUnixTimeMilliseconds(
                    DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()),
                followUpPayload.RootElement.Clone(),
                "1.0",
                null),
            CancellationToken.None);

        var recoveryService = new RecoveryService(
            scenario.Context,
            scenario.VerificationService);
        var started = await recoveryService.BeginAsync(
            new BeginRecoveryRequest(scenario.ActorId, "minio-test-backup"),
            CancellationToken.None);
        var completed = await recoveryService.CompleteAsync(
            new CompleteRecoveryRequest(started.RecoveryOperationId, [scenario.BatchId]),
            CancellationToken.None);

        Assert.True(
            completed.RecoveryStatus == "SUCCEEDED",
            $"Recovery failed: {completed.FailureReason}");
        Assert.Equal("VALID", completed.VerificationStatus);
        Assert.True(await scenario.Context.AuditLogs.AnyAsync(item =>
            item.EntityId == started.RecoveryOperationId.ToString() &&
            item.ActionCode == "RECOVERY_COMPLETE"));

        using var finalPayload = JsonDocument.Parse(
            """{"InspectionId":"after-recovery","ResultStatus":"PASSED"}""");
        var append = await new HashChainService(
                scenario.Context,
                new Sha256HashService())
            .AppendAsync(
                new AppendEventRequest(
                    scenario.BatchId,
                    scenario.ActorId,
                    scenario.OrganizationId,
                    "QUALITY_CHECKED",
                    DateTimeOffset.FromUnixTimeMilliseconds(
                        DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()),
                    finalPayload.RootElement.Clone(),
                    "1.0",
                    null),
                CancellationToken.None);
        Assert.Equal(3, append.ChainSequence);
    }

    [MinioFact]
    public async Task Checkpoint_hash_mismatch_is_invalid()
    {
        await using var scenario = await CreateScenarioAsync();

        var created = await scenario.CheckpointService.CreateAsync(
            scenario.Request,
            CancellationToken.None);
        await scenario.Store.WriteAsync(
            created.ObjectKey,
            SerializeCheckpoint(new string('f', 64), created.ChainSequence),
            CancellationToken.None);

        var verification = await scenario.VerificationService.VerifyAsync(
            new VerifyBatchRequest(
                scenario.BatchId,
                scenario.ActorId,
                null,
                null,
                true),
            CancellationToken.None);

        Assert.Equal(IntegrityVerificationStatus.Invalid, verification.Status);
        Assert.Equal("MISMATCH", verification.CheckpointStatus);
    }

    [MinioFact]
    public async Task Missing_checkpoint_object_is_unable_to_verify_and_is_not_recreated()
    {
        await using var scenario = await CreateScenarioAsync();

        var created = await scenario.CheckpointService.CreateAsync(
            scenario.Request,
            CancellationToken.None);
        var client = CreateMinioClient(TestMinioOptions());
        await client.RemoveObjectAsync(
            new RemoveObjectArgs()
                .WithBucket(TestMinioOptions().Bucket)
                .WithObject(created.ObjectKey));

        var verification = await scenario.VerificationService.VerifyAsync(
            new VerifyBatchRequest(
                scenario.BatchId,
                scenario.ActorId,
                null,
                null,
                true),
            CancellationToken.None);
        var afterVerification = await scenario.Store.ReadAsync(
            created.ObjectKey,
            CancellationToken.None);

        Assert.Equal(IntegrityVerificationStatus.UnableToVerify, verification.Status);
        Assert.Equal("MISSING", verification.CheckpointStatus);
        Assert.Null(afterVerification);
    }

    [MinioFact]
    public async Task Minio_unavailable_fails_closed_as_unable_to_verify()
    {
        await using var scenario = await CreateScenarioAsync();

        await scenario.CheckpointService.CreateAsync(scenario.Request, CancellationToken.None);
        var offlineOptions = TestMinioOptions();
        offlineOptions.Endpoint = "127.0.0.1:1";
        offlineOptions.UseSsl = false;
        var offlineService = new IntegrityVerificationService(
            scenario.Context,
            new Sha256HashService(),
            new MinioCheckpointStore(Options.Create(offlineOptions)));

        var verification = await offlineService.VerifyAsync(
            new VerifyBatchRequest(
                scenario.BatchId,
                scenario.ActorId,
                null,
                null,
                true),
            CancellationToken.None);

        Assert.Equal(IntegrityVerificationStatus.UnableToVerify, verification.Status);
        Assert.Equal("UNAVAILABLE", verification.CheckpointStatus);
        Assert.Contains("No VERIFIED result", verification.Warning);
    }

    [MinioFact]
    public async Task Invalid_credentials_are_rejected_without_exposing_credentials()
    {
        await using var scenario = await CreateScenarioAsync();

        await scenario.CheckpointService.CreateAsync(scenario.Request, CancellationToken.None);
        const string invalidSecret = "invalid-test-secret-not-for-logging";
        var invalidOptions = TestMinioOptions();
        invalidOptions.AccessKey = "invalid-test-access-key";
        invalidOptions.SecretKey = invalidSecret;
        var invalidService = new IntegrityVerificationService(
            scenario.Context,
            new Sha256HashService(),
            new MinioCheckpointStore(Options.Create(invalidOptions)));

        var verification = await invalidService.VerifyAsync(
            new VerifyBatchRequest(
                scenario.BatchId,
                scenario.ActorId,
                null,
                null,
                true),
            CancellationToken.None);

        Assert.Equal(IntegrityVerificationStatus.UnableToVerify, verification.Status);
        Assert.DoesNotContain(invalidSecret, verification.Details ?? string.Empty);
        Assert.DoesNotContain(invalidOptions.AccessKey, verification.Details ?? string.Empty);
    }

    [MinioFact]
    public async Task Missing_bucket_is_not_created_implicitly()
    {
        var options = TestMinioOptions();
        options.Bucket = $"missing-{Guid.NewGuid():N}";
        var store = new MinioCheckpointStore(Options.Create(options));

        await Assert.ThrowsAsync<CheckpointBucketMissingException>(() =>
            store.ReadAsync("checkpoints/not-present.json", CancellationToken.None));
    }

    [MinioFact]
    public async Task Sql_mirror_failure_keeps_authoritative_object_and_retry_reconciles()
    {
        await using var scenario = await CreateScenarioAsync();
        var conflictingMirror = new CheckpointMirror
        {
            CheckpointId = Guid.NewGuid(),
            BatchId = scenario.BatchId,
            ChainSequence = scenario.Request.ChainSequence,
            CheckpointHash = scenario.EventHash,
            CreatedBy = scenario.ActorId,
            CreatedAt = DateTime.UtcNow,
            ObjectKey = $"checkpoints/{Guid.NewGuid():N}.json"
        };
        scenario.Context.CheckpointMirrors.Add(conflictingMirror);
        await scenario.Context.SaveChangesAsync();

        var exception = await Assert.ThrowsAsync<CheckpointMirrorPersistenceException>(() =>
            scenario.CheckpointService.CreateAsync(scenario.Request, CancellationToken.None));
        Assert.Equal(scenario.Request.CheckpointId, exception.CheckpointId);
        var authoritativeObject = await scenario.Store.ReadAsync(
            $"checkpoints/{scenario.Request.CheckpointId:N}.json",
            CancellationToken.None);

        Assert.NotNull(authoritativeObject);
        scenario.Context.ChangeTracker.Clear();
        var storedConflict = await scenario.Context.CheckpointMirrors
            .SingleAsync(item => item.CheckpointId == conflictingMirror.CheckpointId);
        scenario.Context.CheckpointMirrors.Remove(storedConflict);
        await scenario.Context.SaveChangesAsync();
        var retry = await scenario.CheckpointService.CreateAsync(
            scenario.Request,
            CancellationToken.None);

        Assert.Equal("SYNCED", retry.MirrorStatus);
        Assert.True(await scenario.Context.CheckpointMirrors
            .AnyAsync(item => item.CheckpointId == scenario.Request.CheckpointId));
    }

    private static async Task<Scenario> CreateScenarioAsync()
    {
        var connectionString = Environment.GetEnvironmentVariable(
            "AGRI_TEST_SQLSERVER_CONNECTION");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("SQL test database is not configured.");

        var dbConnection = new SqlConnectionStringBuilder(connectionString);
        if (!dbConnection.InitialCatalog.EndsWith("_Test", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Integration tests require a dedicated *_Test database.");

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        var context = new ApplicationDbContext(options);
        await context.Database.MigrateAsync();

        var now = DateTime.UtcNow;
        var organization = new Organization
        {
            OrganizationCode = $"MINIO-{Guid.NewGuid():N}",
            OrganizationName = "MinIO Integration Test",
            OrganizationType = "TEST",
            Status = "ACTIVE",
            CreatedAt = now,
            UpdatedAt = now
        };
        context.Organizations.Add(organization);
        await context.SaveChangesAsync();

        var actor = new UserAccount
        {
            Email = $"minio-{Guid.NewGuid():N}@example.test",
            Username = $"minio-{Guid.NewGuid():N}",
            FullName = "MinIO Test Actor",
            PasswordHash = "integration-test-only",
            Status = "ACTIVE",
            CreatedAt = now,
            UpdatedAt = now
        };
        context.UserAccounts.Add(actor);
        await context.SaveChangesAsync();
        context.OrganizationMembers.Add(new OrganizationMember
        {
            OrganizationId = organization.OrganizationId,
            UserId = actor.UserId,
            MemberStatus = "ACTIVE",
            JoinedAt = now
        });

        var unit = new UnitOfMeasure
        {
            UnitCode = $"M-{Guid.NewGuid():N}"[..30],
            UnitName = "MinIO Test Unit",
            DecimalPrecision = 3
        };
        context.UnitsOfMeasure.Add(unit);
        var category = new ProductCategory
        {
            CategoryCode = $"M-{Guid.NewGuid():N}",
            CategoryName = "MinIO Test Category",
            GroupName = "TEST",
            Status = "ACTIVE"
        };
        context.ProductCategories.Add(category);
        await context.SaveChangesAsync();

        var product = new Product
        {
            ProductCode = $"M-{Guid.NewGuid():N}",
            ProductName = "MinIO Test Product",
            CategoryId = category.CategoryId,
            UnitId = unit.UnitId,
            Status = "ACTIVE"
        };
        var farm = new Farm
        {
            FarmCode = $"M-{Guid.NewGuid():N}",
            FarmName = "MinIO Test Farm",
            OrganizationId = organization.OrganizationId,
            Status = "ACTIVE"
        };
        context.Products.Add(product);
        context.Farms.Add(farm);
        await context.SaveChangesAsync();

        var batch = new Batch
        {
            BatchCode = $"M-{Guid.NewGuid():N}",
            ProductId = product.ProductId,
            FarmId = farm.FarmId,
            OrganizationId = organization.OrganizationId,
            InitialQuantity = 1m,
            UnitId = unit.UnitId,
            LifecycleStatus = "PRODUCED",
            VerificationStatus = "UNVERIFIED",
            RecallStatus = "NONE",
            CreatedBy = actor.UserId,
            CreatedAt = now,
            UpdatedAt = now
        };
        context.Batches.Add(batch);
        if (!await context.EventTypeConfigs.AnyAsync(item =>
                item.EventTypeCode == "BATCH_CREATED"))
        {
            context.EventTypeConfigs.Add(new EventTypeConfig
            {
                EventTypeCode = "BATCH_CREATED",
                EventName = "BATCH_CREATED",
                DefaultSchemaVersion = "1.0",
                IsActive = true
            });
        }
        if (!await context.EventTypeConfigs.AnyAsync(item =>
                item.EventTypeCode == "QUALITY_CHECKED"))
        {
            context.EventTypeConfigs.Add(new EventTypeConfig
            {
                EventTypeCode = "QUALITY_CHECKED",
                EventName = "QUALITY_CHECKED",
                DefaultSchemaVersion = "1.0",
                IsActive = true
            });
        }
        await context.SaveChangesAsync();

        using var payload = JsonDocument.Parse(JsonSerializer.Serialize(new
        {
            BatchCode = batch.BatchCode,
            InitialQuantity = "1.000",
            UnitId = unit.UnitId
        }));
        var hasher = new Sha256HashService();
        var eventType = await context.EventTypeConfigs
            .SingleAsync(item => item.EventTypeCode == "BATCH_CREATED");
        var eventId = ((await context.TraceabilityEvents
            .Select(item => (long?)item.EventId)
            .MaxAsync()) ?? 0) + 1;
        var recordedAt = DateTimeOffset.FromUnixTimeMilliseconds(
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        var envelope = new EventEnvelope(
            "1.0",
            eventId.ToString(CultureInfo.InvariantCulture),
            batch.BatchId.ToString(CultureInfo.InvariantCulture),
            "BATCH_CREATED",
            organization.OrganizationId.ToString(CultureInfo.InvariantCulture),
            actor.UserId.ToString(CultureInfo.InvariantCulture),
            recordedAt.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture),
            recordedAt.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture),
            "1",
            "GENESIS",
            payload.RootElement.Clone());
        var canonicalEnvelope = hasher.Canonicalize(envelope);
        var currentHash = hasher.ComputeHash(envelope);
        using var canonicalDocument = JsonDocument.Parse(canonicalEnvelope);
        var eventData = canonicalDocument.RootElement.GetProperty("Payload").GetRawText();

        await context.Database.OpenConnectionAsync();
        try
        {
            await context.Database.ExecuteSqlRawAsync(
                "SET IDENTITY_INSERT [dbo].[TraceabilityEvent] ON;");
            try
            {
                await context.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT INTO [dbo].[TraceabilityEvent]
                        ([EventId],[BatchId],[EventTypeId],[ChainSequence],[EventTime],[SubmittedAt],[RecordedAt],
                         [ActorId],[OrganizationId],[LocationText],[Description],[EventData],[PreviousHash],
                         [CurrentHash],[HashAlgorithm],[SchemaVersion],[CanonicalizationVersion],[TransformationId],[IsPublic])
                    VALUES
                        ({eventId},{batch.BatchId},{eventType.EventTypeId},1,{recordedAt.UtcDateTime},NULL,
                         {recordedAt.UtcDateTime},{actor.UserId},{organization.OrganizationId},NULL,NULL,
                         {eventData},'GENESIS',{currentHash},'SHA-256','1.0','1.0',NULL,0);
                    """);
            }
            finally
            {
                await context.Database.ExecuteSqlRawAsync(
                    "SET IDENTITY_INSERT [dbo].[TraceabilityEvent] OFF;");
            }
        }
        finally
        {
            await context.Database.CloseConnectionAsync();
        }

        var store = new MinioCheckpointStore(Options.Create(TestMinioOptions()));
        var verification = new IntegrityVerificationService(context, hasher, store);
        var request = new CreateCheckpointRequest(
            Guid.NewGuid(),
            batch.BatchId,
            1,
            actor.UserId);
        return new Scenario(
            context,
            batch.BatchId,
            actor.UserId,
            organization.OrganizationId,
            currentHash,
            request,
            store,
            verification,
            new CheckpointService(context, verification, store));
    }

    private static string ReadCheckpointHash(byte[] content)
    {
        using var document = JsonDocument.Parse(content);
        return document.RootElement.GetProperty("checkpointHash").GetString()!;
    }

    private static byte[] SerializeCheckpoint(string hash, long sequence) =>
        Encoding.UTF8.GetBytes(
            JsonSerializer.Serialize(new { checkpointHash = hash, chainSequence = sequence }));

    private static MinioCheckpointOptions TestMinioOptions() => new()
    {
        Endpoint = RequiredEnvironmentVariable("AGRI_TEST_MINIO_ENDPOINT"),
        Bucket = RequiredEnvironmentVariable("AGRI_TEST_MINIO_BUCKET"),
        AccessKey = RequiredEnvironmentVariable("AGRI_TEST_MINIO_ACCESS_KEY"),
        SecretKey = RequiredEnvironmentVariable("AGRI_TEST_MINIO_SECRET_KEY"),
        UseSsl = bool.TryParse(
            Environment.GetEnvironmentVariable("AGRI_TEST_MINIO_USE_SSL"),
            out var useSsl) && useSsl
    };

    private static string RequiredEnvironmentVariable(string name) =>
        Environment.GetEnvironmentVariable(name)
        ?? throw new InvalidOperationException($"{name} is required.");

    private static IMinioClient CreateMinioClient(MinioCheckpointOptions options) =>
        new MinioClient()
            .WithEndpoint(options.Endpoint)
            .WithCredentials(options.AccessKey, options.SecretKey)
            .WithSSL(options.UseSsl)
            .Build();

    private sealed record Scenario(
        ApplicationDbContext Context,
        long BatchId,
        long ActorId,
        long OrganizationId,
        string EventHash,
        CreateCheckpointRequest Request,
        MinioCheckpointStore Store,
        IntegrityVerificationService VerificationService,
        CheckpointService CheckpointService) : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => Context.DisposeAsync();
    }
}

public sealed class MinioFactAttribute : FactAttribute
{
    public MinioFactAttribute()
    {
        var requiredVariables = new[]
        {
            "AGRI_TEST_SQLSERVER_CONNECTION",
            "AGRI_TEST_MINIO_ENDPOINT",
            "AGRI_TEST_MINIO_BUCKET",
            "AGRI_TEST_MINIO_ACCESS_KEY",
            "AGRI_TEST_MINIO_SECRET_KEY"
        };
        if (requiredVariables.Any(name =>
                string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(name))))
        {
            Skip = "Configure a dedicated *_Test SQL database and AGRI_TEST_MINIO_* variables to run real MinIO integration tests.";
            return;
        }

        var connection = new SqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable("AGRI_TEST_SQLSERVER_CONNECTION"));
        if (!connection.InitialCatalog.EndsWith("_Test", StringComparison.OrdinalIgnoreCase))
            Skip = "MinIO integration tests require a dedicated SQL database ending in _Test.";
    }
}
