using System.Text.Json;
using AgriTraceability.Application.Interfaces;
using AgriTraceability.Domain.Entities;
using AgriTraceability.Infrastructure.Persistence.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AgriTraceability.IntegrationTests;

[Collection(SqlServerTestCollection.Name)]
public sealed class HashChainAppendIntegrationTests
{
    [SqlServerFact]
    public async Task Genesis_next_and_concurrent_appends_create_contiguous_chain()
    {
        var factory = new WebApplicationFactory<Program>();
        await using var seedScope = factory.Services.CreateAsyncScope();
        var seedContext = seedScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await seedContext.Database.MigrateAsync();

        var org = new Organization
        {
            OrganizationCode = $"HC-{Guid.NewGuid():N}",
            OrganizationName = "Hash chain test",
            OrganizationType = "TEST",
            Status = "ACTIVE",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        seedContext.Organizations.Add(org);
        await seedContext.SaveChangesAsync();

        var hasher = seedScope.ServiceProvider.GetRequiredService<IPasswordHasher<UserAccount>>();
        var actor = new UserAccount
        {
            Email = $"hash-{Guid.NewGuid():N}@example.test",
            Username = $"hash-{Guid.NewGuid():N}",
            FullName = "Hash Chain Actor",
            PasswordHash = hasher.HashPassword(new UserAccount(), "TestPassword123!"),
            Status = "ACTIVE",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        seedContext.UserAccounts.Add(actor);
        await seedContext.SaveChangesAsync();
        seedContext.OrganizationMembers.Add(new OrganizationMember
        {
            OrganizationId = org.OrganizationId,
            UserId = actor.UserId,
            MemberStatus = "ACTIVE",
            JoinedAt = DateTime.UtcNow
        });
        await seedContext.SaveChangesAsync();

        var unit = new UnitOfMeasure
        {
            UnitCode = $"HC-{Guid.NewGuid():N}"[..30],
            UnitName = "Hash Chain Unit",
            DecimalPrecision = 3
        };
        seedContext.UnitsOfMeasure.Add(unit);
        await seedContext.SaveChangesAsync();

        var category = new ProductCategory
        {
            CategoryCode = $"HC-{Guid.NewGuid():N}",
            CategoryName = "Hash Chain Category",
            GroupName = "TEST",
            Status = "ACTIVE"
        };
        seedContext.ProductCategories.Add(category);
        await seedContext.SaveChangesAsync();

        var product = new Product
        {
            ProductCode = $"HC-{Guid.NewGuid():N}",
            ProductName = "Hash Chain Product",
            CategoryId = category.CategoryId,
            UnitId = unit.UnitId,
            Status = "ACTIVE"
        };
        seedContext.Products.Add(product);
        await seedContext.SaveChangesAsync();

        var farm = new Farm
        {
            FarmCode = $"HC-{Guid.NewGuid():N}",
            FarmName = "Hash Chain Farm",
            OrganizationId = org.OrganizationId,
            Status = "ACTIVE"
        };
        seedContext.Farms.Add(farm);
        await seedContext.SaveChangesAsync();

        var batch = new Batch
        {
            BatchCode = $"HC-{Guid.NewGuid():N}",
            ProductId = product.ProductId,
            FarmId = farm.FarmId,
            OrganizationId = org.OrganizationId,
            InitialQuantity = 1m,
            UnitId = unit.UnitId,
            LifecycleStatus = "PRODUCED",
            VerificationStatus = "UNVERIFIED",
            RecallStatus = "NONE",
            CreatedBy = actor.UserId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        seedContext.Batches.Add(batch);
        await seedContext.SaveChangesAsync();

        foreach (var eventTypeCode in new[] { "BATCH_CREATED", "QUALITY_CHECKED" })
        {
            if (!await seedContext.EventTypeConfigs.AnyAsync(
                    item => item.EventTypeCode == eventTypeCode))
            {
                seedContext.EventTypeConfigs.Add(new EventTypeConfig
                {
                    EventTypeCode = eventTypeCode,
                    EventName = eventTypeCode,
                    DefaultSchemaVersion = "1.0",
                    IsActive = true
                });
            }
        }
        await seedContext.SaveChangesAsync();

        async Task<AppendEventResult> AppendAsync(
            string eventType,
            string payloadJson,
            string? idempotencyKey = null)
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IHashChainService>();
            using var payload = JsonDocument.Parse(payloadJson);
            return await service.AppendAsync(new AppendEventRequest(
                batch.BatchId,
                actor.UserId,
                org.OrganizationId,
                eventType,
                DateTimeOffset.Parse("2026-12-05T00:00:00Z"),
                payload.RootElement.Clone(),
                "1.0",
                idempotencyKey), CancellationToken.None);
        }

        var genesis = await AppendAsync(
            "BATCH_CREATED",
            """{"BatchCode":"HC-GENESIS","InitialQuantity":"1.000","UnitId":1}""",
            "genesis-key");
        Assert.Equal(1, genesis.ChainSequence);
        Assert.Equal("GENESIS", genesis.PreviousHash);
        Assert.Equal(64, genesis.CurrentHash.Length);

        var replay = await AppendAsync(
            "BATCH_CREATED",
            """{"BatchCode":"HC-GENESIS","InitialQuantity":"1.000","UnitId":1}""",
            "genesis-key");
        Assert.Equal(genesis.EventId, replay.EventId);
        Assert.Equal(genesis.CurrentHash, replay.CurrentHash);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            AppendAsync(
                "BATCH_CREATED",
                """{"BatchCode":"HC-DIFFERENT","InitialQuantity":"2.000","UnitId":1}""",
                "genesis-key"));

        var concurrent = await Task.WhenAll(
            AppendAsync("QUALITY_CHECKED", """{"InspectionId":"1","ResultStatus":"PASSED"}"""),
            AppendAsync("QUALITY_CHECKED", """{"InspectionId":"2","ResultStatus":"FAILED"}"""));

        Assert.Equal(2, concurrent.Length);
        Assert.Equal(new[] { 2L, 3L }.Order(), concurrent.Select(item => item.ChainSequence).Order());
        Assert.Single(concurrent.Where(item => item.PreviousHash == genesis.CurrentHash));

        await using var verifyScope = factory.Services.CreateAsyncScope();
        var verifyContext = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var stored = await verifyContext.TraceabilityEvents
            .AsNoTracking()
            .Where(item => item.BatchId == batch.BatchId)
            .OrderBy(item => item.ChainSequence)
            .ToListAsync();
        Assert.Equal(3, stored.Count);
        Assert.Equal(new[] { 1L, 2L, 3L }, stored.Select(item => item.ChainSequence));
        Assert.Equal("GENESIS", stored[0].PreviousHash);
        Assert.Equal(stored[0].CurrentHash, stored[1].PreviousHash);
        Assert.Equal(stored[1].CurrentHash, stored[2].PreviousHash);

        var hashService = verifyScope.ServiceProvider.GetRequiredService<IHashService>();
        using var genesisPayload = JsonDocument.Parse(stored[0].EventData);
        Assert.Equal(genesis.EventId, stored[0].EventId);
        Assert.Equal(
            genesis.RecordedAt.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'"),
            DateTime.SpecifyKind(stored[0].RecordedAt, DateTimeKind.Utc)
                .ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'"));
        var genesisRecomputed = hashService.ComputeHash(new EventEnvelope(
            stored[0].SchemaVersion,
            stored[0].EventId.ToString(),
            stored[0].BatchId.ToString(),
            "BATCH_CREATED",
            stored[0].OrganizationId.ToString(),
            stored[0].ActorId.ToString(),
            DateTime.SpecifyKind(stored[0].EventTime, DateTimeKind.Utc)
                .ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'"),
            DateTime.SpecifyKind(stored[0].RecordedAt, DateTimeKind.Utc)
                .ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'"),
            stored[0].ChainSequence.ToString(),
            stored[0].PreviousHash,
            genesisPayload.RootElement.Clone()));
        Assert.Equal(genesis.CurrentHash, genesisRecomputed);
        Assert.Equal(stored[0].CurrentHash, genesisRecomputed);

        foreach (var appendResult in concurrent)
        {
            var storedEvent = stored.Single(item => item.ChainSequence == appendResult.ChainSequence);
            Assert.Equal(appendResult.EventId, storedEvent.EventId);
            Assert.Equal(
                appendResult.RecordedAt.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'"),
                DateTime.SpecifyKind(storedEvent.RecordedAt, DateTimeKind.Utc)
                    .ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'"));
        }


        var verification = verifyScope.ServiceProvider
            .GetRequiredService<IIntegrityVerificationService>();
        var valid = await verification.VerifyAsync(
            new VerifyBatchRequest(batch.BatchId, actor.UserId, null, null, false),
            CancellationToken.None);
        Assert.True(valid.Status == IntegrityVerificationStatus.Valid,
            $"Verification failed: {valid.FailureLocation}; {valid.Details}");
        Assert.Equal("CHAIN_ONLY", valid.Basis);
        Assert.Equal(1, valid.ScopeStartSequence);
        Assert.Equal(3, valid.ScopeEndSequence);

        var requiredCheckpoint = await verification.VerifyAsync(
            new VerifyBatchRequest(batch.BatchId, actor.UserId, null, null, true),
            CancellationToken.None);
        Assert.Equal(IntegrityVerificationStatus.UnableToVerify, requiredCheckpoint.Status);
        Assert.Equal("MISSING", requiredCheckpoint.CheckpointStatus);

        var recoveryService = verifyScope.ServiceProvider.GetRequiredService<IRecoveryService>();
        var recovery = await recoveryService.BeginAsync(
            new BeginRecoveryRequest(actor.UserId, "integration-test-backup"),
            CancellationToken.None);
        try
        {
            Assert.Equal("STARTED", recovery.RecoveryStatus);

            var failedRecovery = await recoveryService.CompleteAsync(
                new CompleteRecoveryRequest(recovery.RecoveryOperationId, [batch.BatchId]),
                CancellationToken.None);
            Assert.Equal("FAILED", failedRecovery.RecoveryStatus);
            Assert.Equal("UNABLE_TO_VERIFY", failedRecovery.VerificationStatus);

            var recoveryAudit = await verifyContext.AuditLogs
                .AsNoTracking()
                .Where(item => item.EntityId == recovery.RecoveryOperationId.ToString())
                .OrderBy(item => item.ActionCode)
                .Select(item => item.ActionCode)
                .ToListAsync();
            Assert.Contains("RECOVERY_BEGIN", recoveryAudit);
            Assert.Contains("RECOVERY_COMPLETE", recoveryAudit);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                AppendAsync("QUALITY_CHECKED", """{"InspectionId":"recovery-locked","ResultStatus":"PASSED"}"""));
        }
        finally
        {
            var auditRows = await verifyContext.AuditLogs
                .Where(item => item.EntityId == recovery.RecoveryOperationId.ToString())
                .ToListAsync();
            verifyContext.AuditLogs.RemoveRange(auditRows);
            var recoveryOperation = await verifyContext.RecoveryOperations
                .SingleAsync(item => item.RecoveryOperationId == recovery.RecoveryOperationId);
            verifyContext.RecoveryOperations.Remove(recoveryOperation);
            await verifyContext.SaveChangesAsync();
        }

        var tampered = stored[1];
        var trackedScope = factory.Services.CreateScope();
        var trackedContext = trackedScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var tamperedTracked = await trackedContext.TraceabilityEvents
            .SingleAsync(item => item.EventId == tampered.EventId);
        tamperedTracked.CurrentHash = new string('f', 64);
        await trackedContext.SaveChangesAsync();

        var invalid = await verification.VerifyAsync(
            new VerifyBatchRequest(batch.BatchId, actor.UserId, null, null, false),
            CancellationToken.None);
        Assert.Equal(IntegrityVerificationStatus.Invalid, invalid.Status);
        Assert.True(
            invalid.FailureLocation == "CurrentHash" ||
            invalid.FailureLocation == "PreviousHash",
            $"Unexpected tamper location: {invalid.FailureLocation}; {invalid.Details}");

        tamperedTracked.CurrentHash = tampered.CurrentHash;
        var missingEvent = await trackedContext.TraceabilityEvents
            .SingleAsync(item => item.EventId == tampered.EventId);
        trackedContext.TraceabilityEvents.Remove(missingEvent);
        await trackedContext.SaveChangesAsync();

        var missingSequence = await verification.VerifyAsync(
            new VerifyBatchRequest(batch.BatchId, actor.UserId, null, null, false),
            CancellationToken.None);
        Assert.Equal(IntegrityVerificationStatus.Invalid, missingSequence.Status);
        Assert.Equal("ChainSequence", missingSequence.FailureLocation);

        trackedScope.Dispose();

        await factory.DisposeAsync();
    }
}
