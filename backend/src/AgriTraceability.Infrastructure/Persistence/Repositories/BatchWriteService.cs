using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using AgriTraceability.Application.Common;
using AgriTraceability.Application.DTOs;
using AgriTraceability.Application.Interfaces;
using AgriTraceability.Domain.Entities;
using AgriTraceability.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace AgriTraceability.Infrastructure.Persistence.Repositories;

public sealed class BatchWriteService(
    ApplicationDbContext context,
    IAccessControlService accessControlService,
    IHashChainService hashChainService,
    IConfiguration configuration) : IBatchWriteService
{
    private const string BatchCreatePermission = "batch.create";
    private const string BatchQrManagePermission = "batch.qr.manage";
    private const string BatchCreatedSchemaVersion = "1.0";

    public async Task<OperationResult<BatchCreationResponse>> CreateBatchAsync(
        long userId,
        CreateBatchRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryParsePositiveBigInt(request.ProductId, out var productId) ||
            !TryParsePositiveBigInt(request.FarmId, out var farmId) ||
            !TryParsePositiveBigInt(request.OrganizationId, out var organizationId) ||
            request.HarvestDate.HasValue &&
            request.HarvestDate.Value.UtcDateTime.Ticks % TimeSpan.TicksPerMillisecond != 0)
        {
            return new(OperationStatus.InvalidInput, null);
        }

        if (!TryGetPublicBaseUrl(out var publicBaseUrl))
        {
            return new(OperationStatus.ServiceUnavailable, null);
        }

        if (!TryParseQuantity(
                request.InitialQuantity,
                unitPrecision: null,
                out var initialQuantity,
                out var canonicalQuantity))
        {
            return new(OperationStatus.InvalidInput, null);
        }

        await using var transaction = await context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        if (!await accessControlService.HasOrganizationPermissionAsync(
                userId,
                organizationId,
                BatchCreatePermission,
                cancellationToken))
        {
            return new(OperationStatus.Forbidden, null);
        }

        var product = await (
            from item in context.Products.AsNoTracking()
            join category in context.ProductCategories.AsNoTracking()
                on item.CategoryId equals category.CategoryId
            where item.ProductId == productId &&
                  item.Status == "ACTIVE" &&
                  category.Status == "ACTIVE"
            select new { item.ProductId, item.UnitId })
            .SingleOrDefaultAsync(cancellationToken);
        if (product is null)
        {
            return new(OperationStatus.NotFound, null);
        }
        if (product.UnitId != request.UnitId)
        {
            return new(OperationStatus.InvalidInput, null);
        }

        var farmExists = await context.Farms.AsNoTracking().AnyAsync(
            farm => farm.FarmId == farmId &&
                    farm.OrganizationId == organizationId &&
                    farm.Status == "ACTIVE",
            cancellationToken);
        if (!farmExists)
        {
            return new(OperationStatus.NotFound, null);
        }

        var unit = await context.UnitsOfMeasure.AsNoTracking()
            .Where(item => item.UnitId == request.UnitId)
            .Select(item => new { item.UnitId, item.DecimalPrecision })
            .SingleOrDefaultAsync(cancellationToken);
        if (unit is null)
        {
            return new(OperationStatus.InvalidInput, null);
        }

        if (unit.DecimalPrecision > 3 ||
            !TryParseQuantity(
                request.InitialQuantity,
                unit.DecimalPrecision,
                out initialQuantity,
                out canonicalQuantity))
        {
            return new(OperationStatus.InvalidInput, null);
        }

        var eventType = await context.EventTypeConfigs.AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.EventTypeCode == "BATCH_CREATED" && item.IsActive,
                cancellationToken);
        if (eventType is null ||
            !string.Equals(
                eventType.DefaultSchemaVersion,
                BatchCreatedSchemaVersion,
                StringComparison.Ordinal))
        {
            return new(OperationStatus.ServiceUnavailable, null);
        }

        if (!TryCreateQrUrl(publicBaseUrl, out var qrCode, out var publicPath, out var publicUrl))
        {
            return new(OperationStatus.ServiceUnavailable, null);
        }

        var eventTime = DateTimeOffset.FromUnixTimeMilliseconds(
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        var batchCode = $"BATCH-{Guid.NewGuid():N}";
        var batch = new Batch
        {
            BatchCode = batchCode,
            ProductId = product.ProductId,
            FarmId = farmId,
            OrganizationId = organizationId,
            HarvestDate = request.HarvestDate?.UtcDateTime,
            InitialQuantity = initialQuantity,
            UnitId = unit.UnitId,
            LifecycleStatus = "PRODUCED",
            VerificationStatus = "UNVERIFIED",
            RecallStatus = "NONE",
            CreatedBy = userId,
            CreatedAt = eventTime.UtcDateTime,
            UpdatedAt = eventTime.UtcDateTime
        };
        context.Batches.Add(batch);
        await context.SaveChangesAsync(cancellationToken);

        var payload = JsonSerializer.SerializeToElement(new BatchCreatedPayload(
            batch.BatchCode,
            product.ProductId.ToString(CultureInfo.InvariantCulture),
            farmId.ToString(CultureInfo.InvariantCulture),
            canonicalQuantity,
            unit.UnitId,
            request.HarvestDate.HasValue
                ? FormatTimestamp(request.HarvestDate.Value)
                : null,
            (string?)null));

        var append = await hashChainService.AppendAsync(
            new AppendEventRequest(
                batch.BatchId,
                userId,
                organizationId,
                "BATCH_CREATED",
                eventTime,
                payload,
                eventType.DefaultSchemaVersion),
            cancellationToken);

        var qr = new BatchQR
        {
            BatchId = batch.BatchId,
            QRCodeValue = qrCode,
            PublicPath = publicPath,
            Status = "ACTIVE",
            CreatedAt = eventTime.UtcDateTime
        };
        context.BatchQrs.Add(qr);
        context.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            OrganizationId = organizationId,
            ActionCode = "BATCH_CREATED",
            EntityName = "Batch",
            EntityId = batch.BatchId.ToString(CultureInfo.InvariantCulture),
            ActionTime = eventTime.UtcDateTime,
            Details = $"BatchCode={batchCode};FirstEventId={append.EventId}"
        });
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var response = new BatchCreationResponse(
            batch.BatchId.ToString(CultureInfo.InvariantCulture),
            batch.BatchCode,
            batch.LifecycleStatus,
            batch.VerificationStatus,
            new BatchCreatedEventResponse(
                append.EventId.ToString(CultureInfo.InvariantCulture),
                "BATCH_CREATED",
                append.ChainSequence.ToString(CultureInfo.InvariantCulture),
                append.PreviousHash,
                append.CurrentHash,
                eventTime,
                append.RecordedAt),
            new BatchQrResponse(
                qr.QRId.ToString(CultureInfo.InvariantCulture),
                publicUrl,
                qr.Status));

        return new(OperationStatus.Success, response);
    }

    public async Task<OperationResult<BatchQrOperationResult>> CreateOrGetQrAsync(
        long userId,
        long batchId,
        CancellationToken cancellationToken)
    {
        if (batchId <= 0)
        {
            return new(OperationStatus.InvalidInput, null);
        }

        if (!TryGetPublicBaseUrl(out var publicBaseUrl))
        {
            return new(OperationStatus.ServiceUnavailable, null);
        }

        await using var transaction = await context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var batch = await context.Batches.AsNoTracking()
            .Where(item => item.BatchId == batchId)
            .Select(item => new { item.BatchId, item.OrganizationId })
            .SingleOrDefaultAsync(cancellationToken);
        if (batch is null)
        {
            return new(OperationStatus.NotFound, null);
        }

        if (!await accessControlService.HasOrganizationPermissionAsync(
                userId,
                batch.OrganizationId,
                BatchQrManagePermission,
                cancellationToken))
        {
            return new(OperationStatus.Forbidden, null);
        }

        var existing = await context.BatchQrs
            .SingleOrDefaultAsync(item => item.BatchId == batchId, cancellationToken);
        if (existing is not null)
        {
            if (existing.Status != "ACTIVE" ||
                !TryFormatPublicUrl(publicBaseUrl, existing.PublicPath, out var existingUrl))
            {
                return new(OperationStatus.Conflict, null);
            }

            var existingResult = new BatchQrOperationResult(
                new BatchQrResponse(
                    existing.QRId.ToString(CultureInfo.InvariantCulture),
                    existingUrl,
                    existing.Status),
                Created: false);
            await transaction.CommitAsync(cancellationToken);
            return new(OperationStatus.Success, existingResult);
        }

        if (!TryCreateQrUrl(publicBaseUrl, out var qrCode, out var publicPath, out var publicUrl))
        {
            return new(OperationStatus.ServiceUnavailable, null);
        }

        var now = DateTimeOffset.FromUnixTimeMilliseconds(
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()).UtcDateTime;
        var qr = new BatchQR
        {
            BatchId = batchId,
            QRCodeValue = qrCode,
            PublicPath = publicPath,
            Status = "ACTIVE",
            CreatedAt = now
        };
        context.BatchQrs.Add(qr);
        context.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            OrganizationId = batch.OrganizationId,
            ActionCode = "BATCH_QR_CREATED",
            EntityName = "BatchQR",
            EntityId = batchId.ToString(CultureInfo.InvariantCulture),
            ActionTime = now,
            Details = "Public trace QR created."
        });
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var result = new BatchQrOperationResult(
            new BatchQrResponse(
                qr.QRId.ToString(CultureInfo.InvariantCulture),
                publicUrl,
                qr.Status),
            Created: true);
        return new(OperationStatus.Success, result);
    }

    private bool TryGetPublicBaseUrl(out Uri baseUrl)
    {
        var configuredValue = configuration["PublicTrace:BaseUrl"];
        if (Uri.TryCreate(configuredValue, UriKind.Absolute, out var parsed) &&
            (parsed.Scheme == Uri.UriSchemeHttps || parsed.Scheme == Uri.UriSchemeHttp) &&
            string.IsNullOrEmpty(parsed.UserInfo) &&
            parsed.AbsolutePath == "/" &&
            string.IsNullOrEmpty(parsed.Query) &&
            string.IsNullOrEmpty(parsed.Fragment))
        {
            baseUrl = parsed;
            return true;
        }

        baseUrl = null!;
        return false;
    }

    private static bool TryCreateQrUrl(
        Uri baseUrl,
        out string qrCode,
        out string publicPath,
        out string publicUrl)
    {
        qrCode = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
        publicPath = $"/trace/{qrCode}";
        return TryFormatPublicUrl(baseUrl, publicPath, out publicUrl);
    }

    private static bool TryFormatPublicUrl(
        Uri baseUrl,
        string publicPath,
        out string publicUrl)
    {
        if (Uri.TryCreate(baseUrl, publicPath, out var uri) &&
            uri.AbsolutePath == publicPath)
        {
            publicUrl = uri.AbsoluteUri;
            return true;
        }

        publicUrl = string.Empty;
        return false;
    }

    private static bool TryParsePositiveBigInt(string value, out long parsed) =>
        long.TryParse(
            value,
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out parsed) &&
        parsed > 0 &&
        parsed.ToString(CultureInfo.InvariantCulture) == value;

    private static bool TryParseQuantity(
        string value,
        byte? unitPrecision,
        out decimal quantity,
        out string canonical)
    {
        quantity = 0;
        canonical = string.Empty;
        if (string.IsNullOrEmpty(value) ||
            value.Any(char.IsWhiteSpace) ||
            value.Contains('+') ||
            value.Contains('-') ||
            value.Contains('e') ||
            value.Contains('E') ||
            value.Contains(','))
        {
            return false;
        }

        var separator = value.IndexOf('.');
        var integerPart = separator < 0 ? value : value[..separator];
        var fractionPart = separator < 0 ? string.Empty : value[(separator + 1)..];
        if (integerPart.Length == 0 ||
            integerPart.Length > 15 ||
            integerPart.Any(character => character is < '0' or > '9') ||
            (integerPart.Length > 1 && integerPart[0] == '0') ||
            (separator >= 0 &&
             (fractionPart.Length == 0 ||
              fractionPart.Any(character => character is < '0' or > '9'))))
        {
            return false;
        }

        var meaningfulFraction = fractionPart.TrimEnd('0');
        if (meaningfulFraction.Length > 3 ||
            unitPrecision.HasValue && meaningfulFraction.Length > unitPrecision.Value ||
            !decimal.TryParse(
                value,
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out quantity))
        {
            return false;
        }

        canonical = quantity.ToString("0.000", CultureInfo.InvariantCulture);
        return true;
    }

    private static string FormatTimestamp(DateTimeOffset timestamp) =>
        timestamp.UtcDateTime.ToString(
            "yyyy-MM-dd'T'HH:mm:ss.fff'Z'",
            CultureInfo.InvariantCulture);

    private sealed record BatchCreatedPayload(
        string BatchCode,
        string ProductId,
        string FarmId,
        string InitialQuantity,
        short UnitId,
        string? HarvestDate,
        string? TransformationId);
}
