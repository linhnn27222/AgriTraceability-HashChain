using System.Text.Json;
using AgriTraceability.Application.Common;
using AgriTraceability.Application.DTOs;
using AgriTraceability.Application.Interfaces;
using AgriTraceability.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace AgriTraceability.Infrastructure.Persistence.Repositories;

public sealed class BatchQueryService(
    ApplicationDbContext context,
    IAccessControlService accessControlService) : IBatchService
{
    public async Task<OperationResult<CatalogPage<BatchDto>>> GetBatchesAsync(
        long userId,
        BatchListQuery query,
        CancellationToken cancellationToken)
    {
        if (HasNonUtcOffset(query.CreatedFrom) ||
            HasNonUtcOffset(query.CreatedTo) ||
            (query.CreatedFrom.HasValue &&
             query.CreatedTo.HasValue &&
             query.CreatedFrom > query.CreatedTo))
        {
            return new(OperationStatus.InvalidInput, null);
        }

        var organizationIds = await accessControlService.GetOrganizationIdsWithPermissionAsync(
            userId,
            "batch.read",
            cancellationToken);
        if (organizationIds.Count == 0)
        {
            return new(OperationStatus.Forbidden, null);
        }

        if (query.OrganizationId.HasValue &&
            !organizationIds.Contains(query.OrganizationId.Value))
        {
            return new(OperationStatus.Forbidden, null);
        }

        var allowedOrganizationIds = organizationIds.ToArray();
        var batches =
            from batch in context.Batches.AsNoTracking()
            join product in context.Products.AsNoTracking()
                on batch.ProductId equals product.ProductId
            join category in context.ProductCategories.AsNoTracking()
                on product.CategoryId equals category.CategoryId
            join farm in context.Farms.AsNoTracking()
                on batch.FarmId equals farm.FarmId
            join unit in context.UnitsOfMeasure.AsNoTracking()
                on batch.UnitId equals unit.UnitId
            where allowedOrganizationIds.Contains(batch.OrganizationId)
            select new { batch, product, category, farm, unit };

        if (query.OrganizationId.HasValue)
        {
            batches = batches.Where(row =>
                row.batch.OrganizationId == query.OrganizationId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.BatchCode))
        {
            var batchCode = query.BatchCode.Trim();
            batches = batches.Where(row => row.batch.BatchCode.Contains(batchCode));
        }

        if (query.ProductId.HasValue)
        {
            batches = batches.Where(row => row.batch.ProductId == query.ProductId.Value);
        }

        if (query.CategoryId.HasValue)
        {
            batches = batches.Where(row => row.category.CategoryId == query.CategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.LifecycleStatus))
        {
            batches = batches.Where(row => row.batch.LifecycleStatus == query.LifecycleStatus);
        }

        if (query.VerificationStatus is not null)
        {
            batches = batches.Where(row =>
                row.batch.VerificationStatus == query.VerificationStatus);
        }

        if (query.CreatedFrom.HasValue)
        {
            var createdFrom = query.CreatedFrom.Value.UtcDateTime;
            batches = batches.Where(row => row.batch.CreatedAt >= createdFrom);
        }

        if (query.CreatedTo.HasValue)
        {
            var createdTo = query.CreatedTo.Value.UtcDateTime;
            batches = batches.Where(row => row.batch.CreatedAt <= createdTo);
        }

        var totalCount = await batches.CountAsync(cancellationToken);
        var rows = await batches
            .OrderByDescending(row => row.batch.CreatedAt)
            .ThenBy(row => row.batch.BatchId)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(row => new BatchDto(
                row.batch.BatchId,
                row.batch.BatchCode,
                row.batch.ProductId,
                row.product.ProductCode,
                row.product.ProductName,
                row.product.CategoryId,
                row.category.CategoryName,
                row.batch.FarmId,
                row.farm.FarmName,
                row.batch.OrganizationId,
                row.batch.HarvestDate,
                row.batch.InitialQuantity,
                row.batch.UnitId,
                row.unit.UnitCode,
                row.batch.LifecycleStatus,
                row.batch.VerificationStatus,
                row.batch.RecallStatus,
                row.batch.CreatedBy,
                row.batch.CreatedAt))
            .ToListAsync(cancellationToken);
        var items = rows.Select(batch => batch with
        {
            HarvestDate = AsUtc(batch.HarvestDate),
            CreatedAt = AsUtc(batch.CreatedAt)
        }).ToList();

        return new(
            OperationStatus.Success,
            new CatalogPage<BatchDto>(items, query.Page, query.PageSize, totalCount));
    }

    public async Task<OperationResult<BatchDto>> GetBatchAsync(
        long userId,
        long batchId,
        CancellationToken cancellationToken)
    {
        var organizationId = await context.Batches
            .Where(batch => batch.BatchId == batchId)
            .Select(batch => (long?)batch.OrganizationId)
            .SingleOrDefaultAsync(cancellationToken);
        if (organizationId is null)
        {
            return new(OperationStatus.NotFound, null);
        }

        if (!await accessControlService.HasBatchPermissionAsync(
                userId,
                batchId,
                "batch.read",
                cancellationToken))
        {
            return new(OperationStatus.Forbidden, null);
        }

        var batch = await BatchProjection()
            .SingleOrDefaultAsync(item => item.BatchId == batchId, cancellationToken);
        return batch is null
            ? new(OperationStatus.NotFound, null)
            : new(OperationStatus.Success, batch with
            {
                HarvestDate = AsUtc(batch.HarvestDate),
                CreatedAt = AsUtc(batch.CreatedAt)
            });
    }

    public async Task<OperationResult<CatalogPage<SupplyChainEventDto>>> GetBatchEventsAsync(
        long userId,
        long batchId,
        BatchEventListQuery query,
        CancellationToken cancellationToken)
    {
        if (HasNonUtcOffset(query.FromRecordedAt) ||
            HasNonUtcOffset(query.ToRecordedAt) ||
            (query.FromRecordedAt.HasValue &&
             query.ToRecordedAt.HasValue &&
             query.FromRecordedAt > query.ToRecordedAt))
        {
            return new(OperationStatus.InvalidInput, null);
        }

        var batchExists = await context.Batches.AnyAsync(
            batch => batch.BatchId == batchId,
            cancellationToken);
        if (!batchExists)
        {
            return new(OperationStatus.NotFound, null);
        }

        if (!await accessControlService.HasBatchPermissionAsync(
                userId,
                batchId,
                "batch.read",
                cancellationToken))
        {
            return new(OperationStatus.Forbidden, null);
        }

        var events = from traceEvent in context.TraceabilityEvents.AsNoTracking()
                     join eventType in context.EventTypeConfigs.AsNoTracking()
                         on traceEvent.EventTypeId equals eventType.EventTypeId
                     where traceEvent.BatchId == batchId
                     select new
                     {
                         traceEvent.EventId,
                         traceEvent.BatchId,
                         EventType = eventType.EventTypeCode,
                         traceEvent.ChainSequence,
                         traceEvent.EventTime,
                         traceEvent.RecordedAt,
                         traceEvent.ActorId,
                         traceEvent.OrganizationId,
                         traceEvent.LocationText,
                         traceEvent.Description,
                         traceEvent.EventData,
                         traceEvent.PreviousHash,
                         traceEvent.CurrentHash,
                         traceEvent.SchemaVersion,
                         traceEvent.CanonicalizationVersion,
                         traceEvent.TransformationId
                     };

        if (query.FromRecordedAt.HasValue)
        {
            var fromRecordedAt = query.FromRecordedAt.Value.UtcDateTime;
            events = events.Where(item => item.RecordedAt >= fromRecordedAt);
        }

        if (query.ToRecordedAt.HasValue)
        {
            var toRecordedAt = query.ToRecordedAt.Value.UtcDateTime;
            events = events.Where(item => item.RecordedAt <= toRecordedAt);
        }

        var totalCount = await events.CountAsync(cancellationToken);
        var rows = await events
            .OrderBy(item => item.ChainSequence)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        var items = rows.Select(item => new SupplyChainEventDto(
            item.EventId,
            item.BatchId,
            item.EventType,
            item.ChainSequence,
            AsUtc(item.EventTime),
            AsUtc(item.RecordedAt),
            item.ActorId,
            item.OrganizationId,
            item.LocationText,
            item.Description,
            ParseEventData(item.EventData),
            item.PreviousHash,
            item.CurrentHash,
            item.SchemaVersion,
            item.CanonicalizationVersion,
            item.TransformationId)).ToList();

        return new(
            OperationStatus.Success,
            new CatalogPage<SupplyChainEventDto>(items, query.Page, query.PageSize, totalCount));
    }

    private IQueryable<BatchDto> BatchProjection()
    {
        return
            from batch in context.Batches.AsNoTracking()
            join product in context.Products.AsNoTracking()
                on batch.ProductId equals product.ProductId
            join category in context.ProductCategories.AsNoTracking()
                on product.CategoryId equals category.CategoryId
            join farm in context.Farms.AsNoTracking()
                on batch.FarmId equals farm.FarmId
            join unit in context.UnitsOfMeasure.AsNoTracking()
                on batch.UnitId equals unit.UnitId
            select new BatchDto(
                batch.BatchId,
                batch.BatchCode,
                batch.ProductId,
                product.ProductCode,
                product.ProductName,
                product.CategoryId,
                category.CategoryName,
                batch.FarmId,
                farm.FarmName,
                batch.OrganizationId,
                batch.HarvestDate,
                batch.InitialQuantity,
                batch.UnitId,
                unit.UnitCode,
                batch.LifecycleStatus,
                batch.VerificationStatus,
                batch.RecallStatus,
                batch.CreatedBy,
                batch.CreatedAt);
    }

    private static JsonElement ParseEventData(string eventData)
    {
        using var document = JsonDocument.Parse(eventData);
        return document.RootElement.Clone();
    }

    private static bool HasNonUtcOffset(DateTimeOffset? value) =>
        value.HasValue && value.Value.Offset != TimeSpan.Zero;

    private static DateTime AsUtc(DateTime value) =>
        DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static DateTime? AsUtc(DateTime? value) =>
        value.HasValue ? AsUtc(value.Value) : null;
}
