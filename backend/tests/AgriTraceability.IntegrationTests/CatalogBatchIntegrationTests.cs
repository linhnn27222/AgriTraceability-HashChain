using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using AgriTraceability.Application.DTOs;
using AgriTraceability.Domain.Entities;
using AgriTraceability.Infrastructure.Persistence.Context;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AgriTraceability.IntegrationTests;

[Collection(SqlServerTestCollection.Name)]
public sealed class CatalogBatchIntegrationTests :
    IClassFixture<WebApplicationFactory<Program>>,
    IDisposable
{
    private const string TestPassword = "Catalog-Test-Password-123!";
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public CatalogBatchIntegrationTests(WebApplicationFactory<Program> factory)
    {
        var connectionString = Environment.GetEnvironmentVariable(
            "AGRI_TEST_SQLSERVER_CONNECTION")
            ?? throw new InvalidOperationException(
                "AGRI_TEST_SQLSERVER_CONNECTION must be configured for this test.");
        var secretBytes = RandomNumberGenerator.GetBytes(32);
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:SqlServer", connectionString);
            builder.UseSetting("Jwt:Issuer", "AgriTraceability.IntegrationTests");
            builder.UseSetting("Jwt:Audience", "AgriTraceability.IntegrationTests");
            builder.UseSetting("Jwt:SecretKey", Convert.ToBase64String(secretBytes));
            builder.UseSetting("PublicTrace:BaseUrl", "https://trace.example.test");
        });
        _client = _factory.CreateClient();
    }

    [SqlServerFact]
    public async Task Batch_creation_commits_batch_genesis_event_and_qr_together()
    {
        var producer = await CreateUserAsync("Producer");
        var accessToken = await LoginAsync(producer.Email);
        await GrantPermissionAsync(
            "batch.create",
            "Create batches",
            producer.RoleId);
        await EnsureBatchCreatedEventTypeAsync();
        var inputs = await CreateBatchInputsAsync(producer);

        using var request = AuthenticatedRequest(
            HttpMethod.Post,
            "/api/v1/batches",
            accessToken,
            new
            {
                productId = inputs.ProductId.ToString(),
                farmId = inputs.FarmId.ToString(),
                organizationId = producer.OrganizationId.ToString(),
                initialQuantity = "12.5",
                unitId = inputs.UnitId,
                harvestDate = (DateTimeOffset?)null
            });
        using var response = await _client.SendAsync(request);
        Assert.True(
            response.StatusCode == HttpStatusCode.Created,
            await response.Content.ReadAsStringAsync());
        var created = await response.Content.ReadFromJsonAsync<BatchCreationResponse>();
        Assert.NotNull(created);
        Assert.Equal("PRODUCED", created.LifecycleStatus);
        Assert.Equal("UNVERIFIED", created.VerificationStatus);
        Assert.Equal("BATCH_CREATED", created.FirstEvent.EventType);
        Assert.Equal("1", created.FirstEvent.ChainSequence);
        Assert.Equal("GENESIS", created.FirstEvent.PreviousHash);
        Assert.StartsWith(
            "https://trace.example.test/trace/",
            created.Qr.PublicUrl,
            StringComparison.Ordinal);

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var batchId = long.Parse(created.BatchId);
        var batch = await context.Batches.SingleAsync(item => item.BatchId == batchId);
        Assert.Equal(12.5m, batch.InitialQuantity);

        var traceEvent = await context.TraceabilityEvents
            .SingleAsync(item => item.BatchId == batchId);
        Assert.Equal(1, traceEvent.ChainSequence);
        Assert.Equal("GENESIS", traceEvent.PreviousHash);
        Assert.Equal(created.FirstEvent.CurrentHash, traceEvent.CurrentHash);
        using var eventDocument = JsonDocument.Parse(traceEvent.EventData);
        var payload = eventDocument.RootElement;
        Assert.Equal("12.500", payload.GetProperty("InitialQuantity").GetString());
        Assert.Equal(inputs.ProductId.ToString(), payload.GetProperty("ProductId").GetString());
        Assert.True(payload.GetProperty("HarvestDate").ValueKind == JsonValueKind.Null);
        Assert.True(payload.GetProperty("TransformationId").ValueKind == JsonValueKind.Null);

        var qr = await context.BatchQrs.SingleAsync(item => item.BatchId == batchId);
        Assert.Equal("ACTIVE", qr.Status);
        Assert.StartsWith("/trace/", qr.PublicPath, StringComparison.Ordinal);

        await GrantPermissionAsync(
            "batch.qr.manage",
            "Create batch QR codes",
            producer.RoleId);
        using var qrRequest = AuthenticatedRequest(
            HttpMethod.Post,
            $"/api/v1/batches/{batchId}/qr",
            accessToken);
        using var qrResponse = await _client.SendAsync(qrRequest);
        Assert.Equal(HttpStatusCode.OK, qrResponse.StatusCode);
        var existingQr = await qrResponse.Content.ReadFromJsonAsync<BatchQrResponse>();
        Assert.NotNull(existingQr);
        Assert.Equal(created.Qr.QrId, existingQr.QrId);
        Assert.Equal(created.Qr.PublicUrl, existingQr.PublicUrl);

        var publicCode = new Uri(existingQr.PublicUrl).Segments[^1];
        using var publicResponse = await _client.GetAsync(
            $"/api/v1/public/qr/{publicCode}");
        Assert.Equal(HttpStatusCode.OK, publicResponse.StatusCode);
        var publicTrace = await publicResponse.Content
            .ReadFromJsonAsync<PublicTraceResponse>();
        Assert.NotNull(publicTrace);
        Assert.Equal(created.BatchCode, publicTrace.BatchCode);
        Assert.Equal(inputs.ProductName, publicTrace.Product.Name);
        Assert.NotEqual(0, publicTrace.Verification.VerifiedAt.Ticks);

        using var unknownResponse = await _client.GetAsync(
            "/api/v1/public/qr/not-a-real-opaque-code");
        Assert.Equal(HttpStatusCode.NotFound, unknownResponse.StatusCode);
    }

    [SqlServerFact]
    public async Task Batch_creation_rejects_quantity_precision_above_unit_limit()
    {
        var producer = await CreateUserAsync("Producer");
        var accessToken = await LoginAsync(producer.Email);
        await GrantPermissionAsync(
            "batch.create",
            "Create batches",
            producer.RoleId);
        await EnsureBatchCreatedEventTypeAsync();
        var inputs = await CreateBatchInputsAsync(producer, decimalPrecision: 1);

        using var request = AuthenticatedRequest(
            HttpMethod.Post,
            "/api/v1/batches",
            accessToken,
            new
            {
                productId = inputs.ProductId.ToString(),
                farmId = inputs.FarmId.ToString(),
                organizationId = producer.OrganizationId.ToString(),
                initialQuantity = "12.34",
                unitId = inputs.UnitId,
                harvestDate = (DateTimeOffset?)null
            });
        using var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(
            0,
            await context.Batches.CountAsync(
                item => item.OrganizationId == producer.OrganizationId));
    }

    [SqlServerFact]
    public async Task Unapproved_event_and_late_event_requests_are_rejected()
    {
        var producer = await CreateUserAsync("Producer");
        var accessToken = await LoginAsync(producer.Email);
        await GrantPermissionAsync(
            "batch.event.create",
            "Create approved supply-chain events",
            producer.RoleId);
        await GrantPermissionAsync(
            "batch.create",
            "Create batches",
            producer.RoleId);
        var inputs = await CreateBatchInputsAsync(producer);
        await EnsureBatchCreatedEventTypeAsync();
        using var batchRequest = AuthenticatedRequest(
            HttpMethod.Post,
            "/api/v1/batches",
            accessToken,
            new
            {
                productId = inputs.ProductId.ToString(),
                farmId = inputs.FarmId.ToString(),
                organizationId = producer.OrganizationId.ToString(),
                initialQuantity = "12.500",
                unitId = inputs.UnitId,
                harvestDate = (DateTimeOffset?)null
            });
        using var batchResponse = await _client.SendAsync(batchRequest);
        Assert.True(
            batchResponse.StatusCode == HttpStatusCode.Created,
            await batchResponse.Content.ReadAsStringAsync());
        var batchCreated = await batchResponse.Content.ReadFromJsonAsync<BatchCreationResponse>();
        Assert.NotNull(batchCreated);
        var batchId = long.Parse(batchCreated.BatchId);

        using var eventRequest = AuthenticatedRequest(
            HttpMethod.Post,
            $"/api/v1/batches/{batchId}/events",
            accessToken,
            new
            {
                eventType = "HARVESTED",
                eventTime = "2026-12-05T01:00:00Z",
                payload = new
                {
                    Quantity = "12.000",
                    UnitId = 1
                }
            });
        using var eventResponse = await _client.SendAsync(eventRequest);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, eventResponse.StatusCode);

        using var lateRequest = AuthenticatedRequest(
            HttpMethod.Post,
            $"/api/v1/batches/{batchId}/late-event-requests",
            accessToken,
            new
            {
                eventType = "HARVESTED",
                eventTime = "2026-12-04T01:00:00Z",
                lateReason = "Network unavailable",
                location = "Test location",
                description = "Test late event",
                eventData = new
                {
                    Quantity = "12.000",
                    UnitId = 1
                }
            });
        using var lateResponse = await _client.SendAsync(lateRequest);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, lateResponse.StatusCode);
    }

    [SqlServerFact]
    public async Task Transfer_full_receipt_is_atomic_and_confirmed_once()
    {
        var sender = await CreateUserAsync("Distributor");
        var receiver = await CreateUserAsync("Processor");
        var senderToken = await LoginAsync(sender.Email);
        var receiverToken = await LoginAsync(receiver.Email);
        await GrantPermissionAsync(
            "batch.event.create",
            "Create approved supply-chain events",
            sender.RoleId);
        await GrantPermissionAsync(
            "batch.event.create",
            "Create approved supply-chain events",
            receiver.RoleId);
        await GrantPermissionAsync(
            "batch.create",
            "Create batches",
            sender.RoleId);
        var inputs = await CreateBatchInputsAsync(sender);
        using var batchRequest = AuthenticatedRequest(
            HttpMethod.Post,
            "/api/v1/batches",
            senderToken,
            new
            {
                productId = inputs.ProductId.ToString(),
                farmId = inputs.FarmId.ToString(),
                organizationId = sender.OrganizationId.ToString(),
                initialQuantity = "12.500",
                unitId = inputs.UnitId,
                harvestDate = (DateTimeOffset?)null
            });
        using var batchResponse = await _client.SendAsync(batchRequest);
        Assert.True(
            batchResponse.StatusCode == HttpStatusCode.Created,
            await batchResponse.Content.ReadAsStringAsync());
        var batchCreated = await batchResponse.Content.ReadFromJsonAsync<BatchCreationResponse>();
        Assert.NotNull(batchCreated);

        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var batchId = long.Parse(batchCreated.BatchId);
            var body = new
            {
                receiverOrganizationId = receiver.OrganizationId.ToString(),
                transferTime = DateTimeOffset.FromUnixTimeMilliseconds(
                    DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()),
                location = (string?)null,
                note = "Stage 4 transfer test",
                lines = new[]
                {
                    new
                    {
                        batchId = batchId.ToString(),
                        transferredQuantity = "12.500",
                        unitId = inputs.UnitId
                    }
                }
            };
            using var correctedRequest = AuthenticatedRequest(
                HttpMethod.Post,
                "/api/v1/transfers",
                senderToken,
                body,
                idempotencyKey: "transfer-full-receipt-test");
            using var transferResponse = await _client.SendAsync(correctedRequest);
            Assert.True(
                transferResponse.StatusCode == HttpStatusCode.Created,
                await transferResponse.Content.ReadAsStringAsync());
            var created = await transferResponse.Content.ReadFromJsonAsync<TransferCreationResponse>();
            Assert.NotNull(created);
            var line = created.Lines.Single();

            var receiptEventTime = DateTimeOffset.FromUnixTimeMilliseconds(
                DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            using var receiptRequest = AuthenticatedRequest(
                HttpMethod.Post,
                $"/api/v1/transfers/{created.TransferRequestId}/lines/{line.TransferLineId}/receipts",
                receiverToken,
                new
                {
                    acceptedQuantity = "12.500",
                    rejectedQuantity = "0",
                    unitId = inputs.UnitId,
                    reason = (string?)null,
                    eventTime = receiptEventTime
                },
                idempotencyKey: "receipt-full-test");
            using var receiptResponse = await _client.SendAsync(receiptRequest);
            Assert.True(
                receiptResponse.StatusCode == HttpStatusCode.Created,
                await receiptResponse.Content.ReadAsStringAsync());
            var receipt = await receiptResponse.Content.ReadFromJsonAsync<TransferReceiptResponse>();
            Assert.NotNull(receipt);
            Assert.Equal("CONFIRMED", receipt.LineStatus);
            Assert.NotNull(receipt.TransferConfirmedEventId);

            var lineEntity = await context.TransferLines
                .SingleAsync(item => item.TransferLineId == long.Parse(line.TransferLineId));
            Assert.Equal("CONFIRMED", lineEntity.Status);
            Assert.NotNull(lineEntity.TransferConfirmedEventId);

            var receiptEntity = await context.TransferReceipts
                .SingleAsync(item => item.TransferReceiptId == long.Parse(receipt.ReceiptId));
            Assert.Equal(12.5m, receiptEntity.AcceptedQuantity);
            Assert.Equal(0m, receiptEntity.RejectedQuantity);

            using var replayRequest = AuthenticatedRequest(
                HttpMethod.Post,
                $"/api/v1/transfers/{created.TransferRequestId}/lines/{line.TransferLineId}/receipts",
                receiverToken,
                new
                {
                    acceptedQuantity = "12.500",
                    rejectedQuantity = "0",
                    unitId = inputs.UnitId,
                    reason = (string?)null,
                    eventTime = receiptEventTime
                },
                idempotencyKey: "receipt-full-test");
            using var replayResponse = await _client.SendAsync(replayRequest);
            Assert.Equal(HttpStatusCode.Created, replayResponse.StatusCode);
            Assert.Equal(
                1,
                await context.TransferReceipts.CountAsync(
                    item => item.TransferLineId == long.Parse(line.TransferLineId)));

            using var conflictRequest = AuthenticatedRequest(
                HttpMethod.Post,
                $"/api/v1/transfers/{created.TransferRequestId}/lines/{line.TransferLineId}/receipts",
                receiverToken,
                new
                {
                    acceptedQuantity = "12.499",
                    rejectedQuantity = "0",
                    unitId = inputs.UnitId,
                    reason = (string?)null,
                    eventTime = receiptEventTime
                },
                idempotencyKey: "receipt-full-test");
            using var conflictResponse = await _client.SendAsync(conflictRequest);
            Assert.Equal(HttpStatusCode.Conflict, conflictResponse.StatusCode);
        }
    }

    [SqlServerFact]
    public async Task Partial_receipt_rejecting_remainder_does_not_confirm()
    {
        var sender = await CreateUserAsync("Distributor");
        var receiver = await CreateUserAsync("Processor");
        var senderToken = await LoginAsync(sender.Email);
        var receiverToken = await LoginAsync(receiver.Email);
        await GrantPermissionAsync("batch.event.create", "Create supply-chain events", sender.RoleId);
        await GrantPermissionAsync("batch.event.create", "Create supply-chain events", receiver.RoleId);
        await GrantPermissionAsync("batch.create", "Create batches", sender.RoleId);
        var inputs = await CreateBatchInputsAsync(sender);

        using var batchRequest = AuthenticatedRequest(
            HttpMethod.Post,
            "/api/v1/batches",
            senderToken,
            new
            {
                productId = inputs.ProductId.ToString(),
                farmId = inputs.FarmId.ToString(),
                organizationId = sender.OrganizationId.ToString(),
                initialQuantity = "12.500",
                unitId = inputs.UnitId,
                harvestDate = (DateTimeOffset?)null
            });
        using var batchResponse = await _client.SendAsync(batchRequest);
        Assert.True(batchResponse.StatusCode == HttpStatusCode.Created,
            await batchResponse.Content.ReadAsStringAsync());
        var batchCreated = await batchResponse.Content.ReadFromJsonAsync<BatchCreationResponse>();
        Assert.NotNull(batchCreated);

        var transferTime = DateTimeOffset.FromUnixTimeMilliseconds(
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        using var transferRequest = AuthenticatedRequest(
            HttpMethod.Post,
            "/api/v1/transfers",
            senderToken,
            new
            {
                receiverOrganizationId = receiver.OrganizationId.ToString(),
                transferTime,
                location = (string?)null,
                note = "Partial receipt test",
                lines = new[]
                {
                    new
                    {
                        batchId = batchCreated.BatchId,
                        transferredQuantity = "12.500",
                        unitId = inputs.UnitId
                    }
                }
            },
            "transfer-partial-reject-test");
        using var transferResponse = await _client.SendAsync(transferRequest);
        Assert.True(transferResponse.StatusCode == HttpStatusCode.Created,
            await transferResponse.Content.ReadAsStringAsync());
        var transfer = await transferResponse.Content.ReadFromJsonAsync<TransferCreationResponse>();
        Assert.NotNull(transfer);
        var line = transfer.Lines.Single();

        var receiptTime = DateTimeOffset.FromUnixTimeMilliseconds(
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        using var partialRequest = AuthenticatedRequest(
            HttpMethod.Post,
            $"/api/v1/transfers/{transfer.TransferRequestId}/lines/{line.TransferLineId}/receipts",
            receiverToken,
            new
            {
                acceptedQuantity = "6.250",
                rejectedQuantity = "3.000",
                unitId = inputs.UnitId,
                reason = "Partial rejection",
                eventTime = receiptTime
            },
            "receipt-partial-test");
        using var partialResponse = await _client.SendAsync(partialRequest);
        Assert.True(partialResponse.StatusCode == HttpStatusCode.Created,
            await partialResponse.Content.ReadAsStringAsync());
        var partial = await partialResponse.Content.ReadFromJsonAsync<TransferReceiptResponse>();
        Assert.NotNull(partial);
        Assert.Equal("PARTIALLY_CONFIRMED", partial.LineStatus);
        Assert.Null(partial.TransferConfirmedEventId);

        using var rejectRequest = AuthenticatedRequest(
            HttpMethod.Post,
            $"/api/v1/transfers/{transfer.TransferRequestId}/lines/{line.TransferLineId}/receipts",
            receiverToken,
            new
            {
                acceptedQuantity = "0",
                rejectedQuantity = "3.250",
                unitId = inputs.UnitId,
                reason = "Remaining quantity rejected",
                eventTime = receiptTime
            },
            "receipt-reject-remainder-test");
        using var rejectResponse = await _client.SendAsync(rejectRequest);
        Assert.True(rejectResponse.StatusCode == HttpStatusCode.Created,
            await rejectResponse.Content.ReadAsStringAsync());
        var rejected = await rejectResponse.Content.ReadFromJsonAsync<TransferReceiptResponse>();
        Assert.NotNull(rejected);
        Assert.Equal("REJECTED", rejected.LineStatus);
        Assert.Null(rejected.TransferConfirmedEventId);

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var lineEntity = await context.TransferLines
            .SingleAsync(item => item.TransferLineId == long.Parse(line.TransferLineId));
        Assert.Equal("REJECTED", lineEntity.Status);
        Assert.Null(lineEntity.TransferConfirmedEventId);
    }

    [SqlServerFact]
    public async Task Quality_and_recall_create_events_atomically()
    {
        var owner = await CreateUserAsync("Processor");
        var token = await LoginAsync(owner.Email);
        await GrantPermissionAsync("batch.create", "Create batches", owner.RoleId);
        await GrantPermissionAsync("batch.event.create", "Create approved events", owner.RoleId);
        await EnsureBatchCreatedEventTypeAsync();
        var inputs = await CreateBatchInputsAsync(owner);

        using var batchRequest = AuthenticatedRequest(
            HttpMethod.Post,
            "/api/v1/batches",
            token,
            new
            {
                productId = inputs.ProductId.ToString(),
                farmId = inputs.FarmId.ToString(),
                organizationId = owner.OrganizationId.ToString(),
                initialQuantity = "12.500",
                unitId = inputs.UnitId,
                harvestDate = (DateTimeOffset?)null
            });
        using var batchResponse = await _client.SendAsync(batchRequest);
        Assert.True(batchResponse.StatusCode == HttpStatusCode.Created,
            await batchResponse.Content.ReadAsStringAsync());
        var batch = await batchResponse.Content.ReadFromJsonAsync<BatchCreationResponse>();
        Assert.NotNull(batch);

        using var qualityRequest = AuthenticatedRequest(
            HttpMethod.Post,
            $"/api/v1/batches/{batch.BatchId}/quality-inspections",
            token,
            new
            {
                criteriaName = "Freshness",
                resultStatus = "PASSED",
                resultDescription = "Passed test",
                evidenceReference = "quality-evidence-1",
                inspectionTime = DateTimeOffset.FromUnixTimeMilliseconds(
                    DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())
            },
            "quality-stage4-test");
        using var qualityResponse = await _client.SendAsync(qualityRequest);
        Assert.True(qualityResponse.StatusCode == HttpStatusCode.Created,
            await qualityResponse.Content.ReadAsStringAsync());
        var quality = await qualityResponse.Content.ReadFromJsonAsync<QualityInspectionResponse>();
        Assert.NotNull(quality);

        using var recallRequest = AuthenticatedRequest(
            HttpMethod.Post,
            "/api/v1/recalls",
            token,
            new
            {
                batchId = batch.BatchId,
                reason = "Safety investigation",
                publicReason = "Safety recall",
                publicInstruction = "Stop distribution"
            },
            "recall-stage4-test");
        using var recallResponse = await _client.SendAsync(recallRequest);
        Assert.True(recallResponse.StatusCode == HttpStatusCode.Created,
            await recallResponse.Content.ReadAsStringAsync());
        var recall = await recallResponse.Content.ReadFromJsonAsync<RecallCreationResponse>();
        Assert.NotNull(recall);
        Assert.Equal("OPEN", recall.Status);

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.True(await context.QualityInspections
            .AnyAsync(item => item.InspectionId == long.Parse(quality.InspectionId)));
        Assert.True(await context.RecallBatches
            .AnyAsync(item => item.RecallId == long.Parse(recall.RecallId)));
    }

    [SqlServerFact]
    public async Task Batch_creation_requires_permission()
    {
        var producer = await CreateUserAsync("Producer");
        var accessToken = await LoginAsync(producer.Email);
        var inputs = await CreateBatchInputsAsync(producer);
        using (var permissionScope = _factory.Services.CreateScope())
        {
            var permissionContext = permissionScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var grantedPermissionIds = await permissionContext.Permissions
                .Where(permission => permission.PermissionCode == "batch.create")
                .Select(permission => permission.PermissionId)
                .ToListAsync();
            var mappings = await permissionContext.RolePermissions
                .Where(mapping =>
                    mapping.RoleId == producer.RoleId &&
                    grantedPermissionIds.Contains(mapping.PermissionId))
                .ToListAsync();
            permissionContext.RolePermissions.RemoveRange(mappings);
            await permissionContext.SaveChangesAsync();
        }

        using var request = AuthenticatedRequest(
            HttpMethod.Post,
            "/api/v1/batches",
            accessToken,
            new
            {
                productId = inputs.ProductId.ToString(),
                farmId = inputs.FarmId.ToString(),
                organizationId = producer.OrganizationId.ToString(),
                initialQuantity = "12.5",
                unitId = inputs.UnitId,
                harvestDate = (DateTimeOffset?)null
            });
        using var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(
            0,
            await context.Batches.CountAsync(
                item => item.OrganizationId == producer.OrganizationId));
    }

    [SqlServerFact]
    public async Task Catalog_management_is_global_but_write_permission_is_admin_scoped()
    {
        var admin = await CreateUserAsync("Administrator");
        var otherAdmin = await CreateUserAsync("Administrator");
        var producer = await CreateUserAsync("Producer");
        var adminToken = await LoginAsync(admin.Email);
        var otherAdminToken = await LoginAsync(otherAdmin.Email);
        var producerToken = await LoginAsync(producer.Email);
        var unitId = await CreateUnitAsync();
        await GrantCatalogPermissionsAsync();

        var categoryRequest = new
        {
            categoryCode = $"CAT-{Guid.NewGuid():N}",
            categoryName = "Leafy vegetables",
            groupName = "Vegetables",
            description = "Integration test category",
            defaultUnitId = unitId
        };
        using var createCategoryRequest = AuthenticatedRequest(
            HttpMethod.Post,
            "/api/v1/catalog/categories",
            adminToken,
            categoryRequest);
        using var createCategoryResponse = await _client.SendAsync(createCategoryRequest);
        Assert.Equal(HttpStatusCode.Created, createCategoryResponse.StatusCode);

        var category = await createCategoryResponse.Content
            .ReadFromJsonAsync<ProductCategoryDto>();
        Assert.NotNull(category);
        Assert.Equal(unitId, category.DefaultUnitId);

        using var createProductRequest = AuthenticatedRequest(
            HttpMethod.Post,
            "/api/v1/catalog/products",
            adminToken,
            new
            {
                productCode = $"PROD-{Guid.NewGuid():N}",
                productName = "Test lettuce",
                categoryId = category.CategoryId,
                variety = "Green",
                description = (string?)null,
                originText = "Test farm",
                unitId
            });
        using var createProductResponse = await _client.SendAsync(createProductRequest);
        Assert.Equal(HttpStatusCode.Created, createProductResponse.StatusCode);
        var product = await createProductResponse.Content.ReadFromJsonAsync<ProductDto>();
        Assert.NotNull(product);
        Assert.Equal(category.CategoryId, product.CategoryId);
        Assert.Equal("ACTIVE", product.Status);

        using var crossOrganizationRead = AuthenticatedRequest(
            HttpMethod.Get,
            "/api/v1/catalog/products",
            otherAdminToken);
        using var crossOrganizationReadResponse = await _client.SendAsync(crossOrganizationRead);
        Assert.Equal(HttpStatusCode.OK, crossOrganizationReadResponse.StatusCode);
        var productPage = await crossOrganizationReadResponse.Content
            .ReadFromJsonAsync<CatalogPage<ProductDto>>();
        Assert.NotNull(productPage);
        Assert.Contains(productPage.Items, item => item.ProductId == product.ProductId);

        using var forbiddenWrite = AuthenticatedRequest(
            HttpMethod.Post,
            "/api/v1/catalog/categories",
            producerToken,
            new
            {
                categoryCode = $"CAT-{Guid.NewGuid():N}",
                categoryName = "Unauthorized category",
                groupName = "Vegetables",
                description = (string?)null,
                defaultUnitId = (short?)null
            });
        using var forbiddenWriteResponse = await _client.SendAsync(forbiddenWrite);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenWriteResponse.StatusCode);

        using var updateCategoryRequest = AuthenticatedRequest(
            HttpMethod.Patch,
            $"/api/v1/catalog/categories/{category.CategoryId}",
            adminToken,
            new
            {
                categoryCode = category.CategoryCode,
                categoryName = category.CategoryName,
                groupName = category.GroupName,
                description = category.Description,
                defaultUnitId = category.DefaultUnitId,
                status = "INACTIVE"
            });
        using var updateCategoryResponse = await _client.SendAsync(updateCategoryRequest);
        Assert.Equal(HttpStatusCode.OK, updateCategoryResponse.StatusCode);

        using var updateExistingProductRequest = AuthenticatedRequest(
            HttpMethod.Patch,
            $"/api/v1/catalog/products/{product.ProductId}",
            adminToken,
            new
            {
                productCode = product.ProductCode,
                productName = product.ProductName,
                categoryId = product.CategoryId,
                variety = product.Variety,
                description = "Updated after category deactivation",
                originText = product.OriginText,
                product.UnitId,
                status = "INACTIVE"
            });
        using var updateExistingProductResponse = await _client.SendAsync(
            updateExistingProductRequest);
        Assert.Equal(HttpStatusCode.OK, updateExistingProductResponse.StatusCode);

        using var inactiveCategoryProductRequest = AuthenticatedRequest(
            HttpMethod.Post,
            "/api/v1/catalog/products",
            adminToken,
            new
            {
                productCode = $"PROD-{Guid.NewGuid():N}",
                productName = "Invalid category product",
                categoryId = category.CategoryId,
                variety = (string?)null,
                description = (string?)null,
                originText = (string?)null,
                unitId
            });
        using var inactiveCategoryProductResponse = await _client.SendAsync(
            inactiveCategoryProductRequest);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, inactiveCategoryProductResponse.StatusCode);
    }

    [SqlServerFact]
    public async Task Batch_queries_filter_by_scope_and_return_events_in_chain_order()
    {
        var producer = await CreateUserAsync("Producer");
        var otherOrganization = await CreateOrganizationAsync();
        var accessToken = await LoginAsync(producer.Email);
        await GrantPermissionAsync("batch.read", "Integration test batch read permission", 2);

        var ownedBatch = await CreateBatchAsync(producer);
        var outOfScopeBatch = await CreateBatchAsync(producer with
        {
            OrganizationId = otherOrganization.OrganizationId
        });
        await CreateEventsAsync(producer, ownedBatch.BatchId);

        using var listRequest = AuthenticatedRequest(
            HttpMethod.Get,
            "/api/v1/batches",
            accessToken);
        using var listResponse = await _client.SendAsync(listRequest);
        Assert.True(
            listResponse.StatusCode == HttpStatusCode.OK,
            await listResponse.Content.ReadAsStringAsync());
        var batchPage = await listResponse.Content.ReadFromJsonAsync<CatalogPage<BatchDto>>();
        Assert.NotNull(batchPage);
        Assert.Contains(batchPage.Items, item => item.BatchId == ownedBatch.BatchId);
        Assert.DoesNotContain(batchPage.Items, item => item.BatchId == outOfScopeBatch.BatchId);
        Assert.Equal(
            DateTimeKind.Utc,
            batchPage.Items.Single(item => item.BatchId == ownedBatch.BatchId).CreatedAt.Kind);

        using var forbiddenBatchRequest = AuthenticatedRequest(
            HttpMethod.Get,
            $"/api/v1/batches/{outOfScopeBatch.BatchId}",
            accessToken);
        using var forbiddenBatchResponse = await _client.SendAsync(forbiddenBatchRequest);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenBatchResponse.StatusCode);

        using var eventRequest = AuthenticatedRequest(
            HttpMethod.Get,
            $"/api/v1/batches/{ownedBatch.BatchId}/events",
            accessToken);
        using var eventResponse = await _client.SendAsync(eventRequest);
        Assert.Equal(HttpStatusCode.OK, eventResponse.StatusCode);
        var events = await eventResponse.Content
            .ReadFromJsonAsync<CatalogPage<SupplyChainEventDto>>();
        Assert.NotNull(events);
        Assert.Equal(new long[] { 1, 2 }, events.Items.Select(item => item.ChainSequence));
        Assert.Equal("HARVESTED", events.Items[1].EventType);
        Assert.Equal(JsonValueKind.Object, events.Items[0].EventData.ValueKind);
        Assert.Equal(DateTimeKind.Utc, events.Items[0].EventTime.Kind);
        Assert.Equal(DateTimeKind.Utc, events.Items[0].RecordedAt.Kind);

        using var invalidRangeRequest = AuthenticatedRequest(
            HttpMethod.Get,
            $"/api/v1/batches/{ownedBatch.BatchId}/events?fromRecordedAt=2026-12-04T10:00:00Z&toRecordedAt=2026-12-04T09:00:00Z",
            accessToken);
        using var invalidRangeResponse = await _client.SendAsync(invalidRangeRequest);
        Assert.Equal(HttpStatusCode.BadRequest, invalidRangeResponse.StatusCode);

        var nonUtcTimestamp = Uri.EscapeDataString("2026-12-04T10:00:00+07:00");
        using var nonUtcRequest = AuthenticatedRequest(
            HttpMethod.Get,
            $"/api/v1/batches/{ownedBatch.BatchId}/events?fromRecordedAt={nonUtcTimestamp}",
            accessToken);
        using var nonUtcResponse = await _client.SendAsync(nonUtcRequest);
        Assert.Equal(HttpStatusCode.BadRequest, nonUtcResponse.StatusCode);
    }

    private async Task<string> LoginAsync(string email)
    {
        using var response = await _client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { login = email, password = TestPassword });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<LoginResult>();
        Assert.NotNull(result);
        return result.AccessToken;
    }

    private async Task<SeededUser> CreateUserAsync(string roleName)
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await context.Database.MigrateAsync();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<UserAccount>>();
        var organization = await CreateOrganizationAsync(context);
        var role = await context.Roles.SingleAsync(item => item.RoleName == roleName);
        var email = $"{roleName.ToLowerInvariant()}-{Guid.NewGuid():N}@example.test";
        var user = new UserAccount
        {
            Email = email,
            Username = $"catalog-{Guid.NewGuid():N}",
            FullName = $"Catalog {roleName}",
            Status = "ACTIVE",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        user.PasswordHash = hasher.HashPassword(user, TestPassword);
        context.UserAccounts.Add(user);
        await context.SaveChangesAsync();

        context.OrganizationMembers.Add(new OrganizationMember
        {
            OrganizationId = organization.OrganizationId,
            UserId = user.UserId,
            MemberStatus = "ACTIVE",
            JoinedAt = DateTime.UtcNow
        });
        context.UserOrganizationRoles.Add(new UserOrganizationRole
        {
            OrganizationId = organization.OrganizationId,
            UserId = user.UserId,
            RoleId = role.RoleId,
            IsActive = true,
            GrantedBy = user.UserId,
            GrantedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        return new SeededUser(user.UserId, organization.OrganizationId, role.RoleId, email);
    }

    private async Task<Organization> CreateOrganizationAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await context.Database.MigrateAsync();
        return await CreateOrganizationAsync(context);
    }

    private static async Task<Organization> CreateOrganizationAsync(
        ApplicationDbContext context)
    {
        var organization = new Organization
        {
            OrganizationCode = $"IT-{Guid.NewGuid():N}",
            OrganizationName = $"Catalog Integration {Guid.NewGuid():N}",
            OrganizationType = "TEST",
            Status = "ACTIVE",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        context.Organizations.Add(organization);
        await context.SaveChangesAsync();
        return organization;
    }

    private async Task<short> CreateUnitAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await CreateUnitAsync(context);
    }

    private static async Task<short> CreateUnitAsync(
        ApplicationDbContext context,
        byte decimalPrecision = 3)
    {
        var unit = new UnitOfMeasure
        {
            UnitCode = $"U-{Guid.NewGuid():N}"[..30],
            UnitName = "Integration unit",
            DecimalPrecision = decimalPrecision
        };
        context.UnitsOfMeasure.Add(unit);
        await context.SaveChangesAsync();
        return unit.UnitId;
    }

    private async Task GrantCatalogPermissionsAsync()
    {
        await GrantPermissionAsync(
            "catalog.category.read",
            "Read product categories",
            roleId: 1);
        await GrantPermissionAsync(
            "catalog.category.manage",
            "Manage product categories",
            roleId: 1);
        await GrantPermissionAsync(
            "catalog.product.read",
            "Read products",
            roleId: 1);
        await GrantPermissionAsync(
            "catalog.product.manage",
            "Manage products",
            roleId: 1);
    }

    private async Task GrantPermissionAsync(
        string permissionCode,
        string permissionName,
        short roleId)
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var permission = await context.Permissions.SingleOrDefaultAsync(
            item => item.PermissionCode == permissionCode);
        if (permission is null)
        {
            permission = new Permission
            {
                PermissionCode = permissionCode,
                PermissionName = permissionName
            };
            context.Permissions.Add(permission);
            await context.SaveChangesAsync();
        }

        if (!await context.RolePermissions.AnyAsync(
                item => item.RoleId == roleId &&
                        item.PermissionId == permission.PermissionId))
        {
            context.RolePermissions.Add(new RolePermission
            {
                RoleId = roleId,
                PermissionId = permission.PermissionId
            });
            await context.SaveChangesAsync();
        }
    }

    private async Task<Batch> CreateBatchAsync(SeededUser owner)
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var unitId = await CreateUnitAsync(context);
        var category = new ProductCategory
        {
            CategoryCode = $"CAT-{Guid.NewGuid():N}",
            CategoryName = "Batch test category",
            GroupName = "TEST",
            Status = "ACTIVE"
        };
        context.ProductCategories.Add(category);
        await context.SaveChangesAsync();

        var product = new Product
        {
            ProductCode = $"PROD-{Guid.NewGuid():N}",
            ProductName = "Batch test product",
            CategoryId = category.CategoryId,
            UnitId = unitId,
            Status = "ACTIVE"
        };
        var farm = new Farm
        {
            FarmCode = $"FARM-{Guid.NewGuid():N}",
            FarmName = "Batch test farm",
            OrganizationId = owner.OrganizationId,
            Status = "ACTIVE"
        };
        context.Products.Add(product);
        context.Farms.Add(farm);
        await context.SaveChangesAsync();

        var batch = new Batch
        {
            BatchCode = $"BATCH-{Guid.NewGuid():N}",
            ProductId = product.ProductId,
            FarmId = farm.FarmId,
            OrganizationId = owner.OrganizationId,
            InitialQuantity = 10,
            UnitId = unitId,
            LifecycleStatus = "PRODUCED",
            VerificationStatus = "UNVERIFIED",
            RecallStatus = "NONE",
            CreatedBy = owner.UserId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        context.Batches.Add(batch);
        await context.SaveChangesAsync();
        return batch;
    }

    private async Task<(long ProductId, long FarmId, short UnitId, string ProductName)> CreateBatchInputsAsync(
        SeededUser owner,
        byte decimalPrecision = 3)
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var unitId = await CreateUnitAsync(context, decimalPrecision);
        var category = new ProductCategory
        {
            CategoryCode = $"CAT-{Guid.NewGuid():N}",
            CategoryName = "Batch create test category",
            GroupName = "TEST",
            Status = "ACTIVE"
        };
        context.ProductCategories.Add(category);
        await context.SaveChangesAsync();

        var product = new Product
        {
            ProductCode = $"PROD-{Guid.NewGuid():N}",
            ProductName = "Batch create test product",
            CategoryId = category.CategoryId,
            UnitId = unitId,
            Status = "ACTIVE"
        };
        var farm = new Farm
        {
            FarmCode = $"FARM-{Guid.NewGuid():N}",
            FarmName = "Batch create test farm",
            OrganizationId = owner.OrganizationId,
            Status = "ACTIVE"
        };
        context.Products.Add(product);
        context.Farms.Add(farm);
        await context.SaveChangesAsync();
        return (product.ProductId, farm.FarmId, unitId, product.ProductName);
    }

    private async Task EnsureBatchCreatedEventTypeAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        if (await context.EventTypeConfigs.AnyAsync(
                item => item.EventTypeCode == "BATCH_CREATED"))
        {
            return;
        }

        context.EventTypeConfigs.Add(new EventTypeConfig
        {
            EventTypeCode = "BATCH_CREATED",
            EventName = "Batch created integration event",
            DefaultSchemaVersion = "1.0",
            IsActive = true
        });
        await context.SaveChangesAsync();
    }

    private async Task CreateEventsAsync(SeededUser owner, long batchId)
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var eventType = await context.EventTypeConfigs.SingleOrDefaultAsync(
            item => item.EventTypeCode == "HARVESTED");
        if (eventType is null)
        {
            eventType = new EventTypeConfig
            {
                EventTypeCode = "HARVESTED",
                EventName = "Harvested integration event",
                DefaultSchemaVersion = "1.0",
                IsActive = true
            };
            context.EventTypeConfigs.Add(eventType);
            await context.SaveChangesAsync();
        }

        var now = DateTime.UtcNow;
        var firstHash = new string('a', 64);
        context.TraceabilityEvents.AddRange(
            new TraceabilityEvent
            {
                BatchId = batchId,
                EventTypeId = eventType.EventTypeId,
                ChainSequence = 1,
                EventTime = now.AddMinutes(-2),
                RecordedAt = now.AddMinutes(-2),
                ActorId = owner.UserId,
                OrganizationId = owner.OrganizationId,
                EventData = "{}",
                PreviousHash = "GENESIS",
                CurrentHash = firstHash,
                HashAlgorithm = "SHA-256",
                SchemaVersion = "1.0",
                CanonicalizationVersion = "1.0"
            },
            new TraceabilityEvent
            {
                BatchId = batchId,
                EventTypeId = eventType.EventTypeId,
                ChainSequence = 2,
                EventTime = now.AddMinutes(-1),
                RecordedAt = now.AddMinutes(-1),
                ActorId = owner.UserId,
                OrganizationId = owner.OrganizationId,
                EventData = """{"quantity":10}""",
                PreviousHash = firstHash,
                CurrentHash = new string('b', 64),
                HashAlgorithm = "SHA-256",
                SchemaVersion = "1.0",
                CanonicalizationVersion = "1.0"
            });
        await context.SaveChangesAsync();
    }

    private static HttpRequestMessage AuthenticatedRequest(
        HttpMethod method,
        string path,
        string accessToken,
        object? body = null,
        string? idempotencyKey = null)
    {
        var request = new HttpRequestMessage(method, path);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            request.Headers.Add("Idempotency-Key", idempotencyKey);
        }
        return request;
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private sealed record SeededUser(
        long UserId,
        long OrganizationId,
        short RoleId,
        string Email);
}
