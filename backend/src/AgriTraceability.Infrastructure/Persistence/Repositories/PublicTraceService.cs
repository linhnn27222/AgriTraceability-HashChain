using AgriTraceability.Application.DTOs;
using AgriTraceability.Application.Interfaces;
using AgriTraceability.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace AgriTraceability.Infrastructure.Persistence.Repositories;

public sealed class PublicTraceService(
    ApplicationDbContext context,
    IIntegrityVerificationService integrityVerificationService) : IPublicTraceService
{
    public async Task<PublicTraceResponse?> GetByPublicCodeAsync(
        string publicCode,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(publicCode))
        {
            return null;
        }

        var qr = await context.BatchQrs
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Status == "ACTIVE" &&
                        item.QRCodeValue == publicCode,
                cancellationToken);
        if (qr is null)
        {
            return null;
        }

        var batchInfo = await (
            from batch in context.Batches.AsNoTracking()
            join product in context.Products.AsNoTracking()
                on batch.ProductId equals product.ProductId
            join category in context.ProductCategories.AsNoTracking()
                on product.CategoryId equals category.CategoryId
            join organization in context.Organizations.AsNoTracking()
                on batch.OrganizationId equals organization.OrganizationId
            join farm in context.Farms.AsNoTracking()
                on batch.FarmId equals farm.FarmId
            where batch.BatchId == qr.BatchId
            select new
            {
                batch.BatchId,
                batch.BatchCode,
                ProductName = product.ProductName,
                CategoryName = category.CategoryName,
                ProducerName = organization.OrganizationName,
                FarmRegion = farm.ProvinceOrRegion
            }).SingleOrDefaultAsync(cancellationToken);
        if (batchInfo is null)
        {
            return null;
        }

        var publicEvents = await (
            from traceEvent in context.TraceabilityEvents.AsNoTracking()
            join eventType in context.EventTypeConfigs.AsNoTracking()
                on traceEvent.EventTypeId equals eventType.EventTypeId
            where traceEvent.BatchId == qr.BatchId &&
                  traceEvent.IsPublic
            orderby traceEvent.ChainSequence
            select new PublicTraceEventDto(
                eventType.EventTypeCode,
                new DateTime(
                    traceEvent.EventTime.Ticks,
                    DateTimeKind.Utc))).ToListAsync(cancellationToken);

        var verification = await integrityVerificationService.VerifyAsync(
            new VerifyBatchRequest(
                qr.BatchId,
                RequestedBy: null,
                FromSequence: null,
                ToSequence: null,
                CheckpointRequired: false),
            cancellationToken);
        var verifiedAt = DateTimeOffset.FromUnixTimeMilliseconds(
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()).UtcDateTime;

        var publicRecall = await (
            from recallBatch in context.RecallBatches.AsNoTracking()
            join recall in context.Recalls.AsNoTracking()
                on recallBatch.RecallId equals recall.RecallId
            where recallBatch.BatchId == qr.BatchId &&
                  recall.Status == "OPEN" &&
                  (recall.PublicReason != null || recall.PublicInstruction != null)
            orderby recall.CreatedAt descending
            select new PublicTraceRecallDto(
                recall.Status,
                recall.PublicReason,
                recall.PublicInstruction,
                new DateTime(recall.CreatedAt.Ticks, DateTimeKind.Utc)))
            .FirstOrDefaultAsync(cancellationToken);

        var status = verification.Status switch
        {
            IntegrityVerificationStatus.Valid => "VALID",
            IntegrityVerificationStatus.Invalid => "INVALID",
            IntegrityVerificationStatus.UnableToVerify => "UNABLE_TO_VERIFY",
            _ => "UNABLE_TO_VERIFY"
        };

        return new PublicTraceResponse(
            batchInfo.BatchCode,
            new PublicTraceProductDto(
                batchInfo.ProductName,
                batchInfo.CategoryName),
            new PublicTraceProducerDto(batchInfo.ProducerName),
            batchInfo.FarmRegion,
            publicEvents,
            new PublicTraceVerificationDto(
                status,
                verifiedAt,
                verification.Basis,
                verification.CheckpointStatus,
                verification.Warning),
            publicRecall);
    }
}
