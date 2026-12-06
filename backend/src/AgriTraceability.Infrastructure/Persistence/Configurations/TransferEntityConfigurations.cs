using AgriTraceability.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgriTraceability.Infrastructure.Persistence.Configurations;

internal sealed class TransferRequestConfiguration : IEntityTypeConfiguration<TransferRequest>
{
    public void Configure(EntityTypeBuilder<TransferRequest> builder)
    {
        builder.ToTable("TransferRequest", table =>
            table.HasCheckConstraint(
                "CK_TransferRequest_Organizations",
                "[SenderOrganizationId] <> [ReceiverOrganizationId]"));
        builder.HasKey(entity => entity.TransferRequestId);
        builder.Property(entity => entity.TransferTime).HasColumnType("datetime2(3)");
        builder.Property(entity => entity.LocationText).HasMaxLength(500);
        builder.Property(entity => entity.Note).HasMaxLength(2000);
        builder.Property(entity => entity.CreatedAt).HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasOne<Organization>().WithMany().HasForeignKey(entity => entity.SenderOrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Organization>().WithMany().HasForeignKey(entity => entity.ReceiverOrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class TransferLineConfiguration : IEntityTypeConfiguration<TransferLine>
{
    public void Configure(EntityTypeBuilder<TransferLine> builder)
    {
        builder.ToTable("TransferLine", table =>
        {
            table.HasCheckConstraint(
                "CK_TransferLine_TransferredQuantity",
                "[TransferredQuantity] > 0");
            table.HasCheckConstraint(
                "CK_TransferLine_Status",
                "[Status] IN ('PENDING', 'PARTIALLY_CONFIRMED', 'CONFIRMED', 'REJECTED', 'EXPIRED')");
        });
        builder.HasKey(entity => entity.TransferLineId);
        builder.Property(entity => entity.TransferredQuantity).HasPrecision(18, 3);
        builder.Property(entity => entity.Status).HasMaxLength(30).HasDefaultValue("PENDING");
        builder.Property(entity => entity.ExpiresAt).HasColumnType("datetime2(3)");
        builder.HasAlternateKey(entity => new { entity.TransferLineId, entity.BatchId });
        builder.HasIndex(entity => new { entity.TransferRequestId, entity.BatchId }).IsUnique();
        builder.HasIndex(entity => entity.TransferCreatedEventId).IsUnique();
        builder.HasIndex(entity => entity.TransferConfirmedEventId).IsUnique();
        builder.HasOne<TransferRequest>().WithMany().HasForeignKey(entity => entity.TransferRequestId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Batch>().WithMany().HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(entity => entity.UnitId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TraceabilityEvent>().WithMany().HasForeignKey(entity => entity.TransferCreatedEventId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TraceabilityEvent>().WithMany().HasForeignKey(entity => entity.TransferConfirmedEventId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class TransferReservationConfiguration : IEntityTypeConfiguration<TransferReservation>
{
    public void Configure(EntityTypeBuilder<TransferReservation> builder)
    {
        builder.ToTable("TransferReservation", table =>
        {
            table.HasCheckConstraint(
                "CK_TransferReservation_Quantities",
                "[ReservedQuantity] > 0 AND [RemainingReservedQuantity] >= 0 AND [RemainingReservedQuantity] <= [ReservedQuantity]");
            table.HasCheckConstraint(
                "CK_TransferReservation_Expiry",
                "[ExpiresAt] > [CreatedAt]");
            table.HasCheckConstraint(
                "CK_TransferReservation_Status",
                "[Status] IN ('ACTIVE', 'SETTLED', 'EXPIRED', 'RELEASED')");
        });
        builder.HasKey(entity => entity.TransferReservationId);
        builder.Property(entity => entity.ReservedQuantity).HasPrecision(18, 3);
        builder.Property(entity => entity.RemainingReservedQuantity).HasPrecision(18, 3);
        builder.Property(entity => entity.CreatedAt).HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(entity => entity.ExpiresAt).HasColumnType("datetime2(3)");
        builder.Property(entity => entity.Status).HasMaxLength(20).HasDefaultValue("ACTIVE");
        builder.Property(entity => entity.FinalizedAt).HasColumnType("datetime2(3)");
        builder.Property(entity => entity.FinalizationReason).HasMaxLength(500);
        builder.HasAlternateKey(entity => new
        {
            entity.TransferReservationId,
            entity.TransferLineId,
            entity.BatchId
        });
        builder.HasOne<TransferLine>().WithMany().HasForeignKey(entity => entity.TransferLineId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Batch>().WithMany().HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Organization>().WithMany().HasForeignKey(entity => entity.SenderOrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.UpdatedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class TransferReceiptConfiguration : IEntityTypeConfiguration<TransferReceipt>
{
    public void Configure(EntityTypeBuilder<TransferReceipt> builder)
    {
        builder.ToTable("TransferReceipt", table =>
        {
            table.HasCheckConstraint(
                "CK_TransferReceipt_Quantities",
                "[AcceptedQuantity] >= 0 AND [RejectedQuantity] >= 0 AND ([AcceptedQuantity] + [RejectedQuantity]) > 0");
        });
        builder.HasKey(entity => entity.TransferReceiptId);
        builder.Property(entity => entity.AcceptedQuantity).HasPrecision(18, 3).HasDefaultValue(0m);
        builder.Property(entity => entity.RejectedQuantity).HasPrecision(18, 3).HasDefaultValue(0m);
        builder.Property(entity => entity.Reason).HasMaxLength(1000);
        builder.Property(entity => entity.RecordedAt).HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(entity => entity.EventId).IsUnique();
        builder.HasOne<TransferLine>().WithMany()
            .HasForeignKey(entity => new { entity.TransferLineId, entity.BatchId })
            .HasPrincipalKey(entity => new { entity.TransferLineId, entity.BatchId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TransferReservation>().WithMany()
            .HasForeignKey(entity => new
            {
                entity.TransferReservationId,
                entity.TransferLineId,
                entity.BatchId
            })
            .HasPrincipalKey(entity => new
            {
                entity.TransferReservationId,
                entity.TransferLineId,
                entity.BatchId
            })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Batch>().WithMany().HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(entity => entity.UnitId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.RecordedBy)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TraceabilityEvent>().WithMany().HasForeignKey(entity => entity.EventId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
