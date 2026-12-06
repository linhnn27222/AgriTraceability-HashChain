using AgriTraceability.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgriTraceability.Infrastructure.Persistence.Configurations;

internal sealed class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>
{
    public void Configure(EntityTypeBuilder<Shipment> builder)
    {
        builder.ToTable("Shipment", table =>
        {
            table.HasCheckConstraint(
                "CK_Shipment_ArrivedAt",
                "[ArrivedAt] IS NULL OR [StartedAt] IS NULL OR [ArrivedAt] >= [StartedAt]");
            table.HasCheckConstraint(
                "CK_Shipment_Status",
                "[Status] IN ('PLANNED', 'IN_TRANSIT', 'ARRIVED', 'DELIVERED')");
        });
        builder.HasKey(entity => entity.ShipmentId);
        builder.Property(entity => entity.ShipmentCode).HasMaxLength(80).IsRequired();
        builder.Property(entity => entity.OriginLocation).HasMaxLength(500).IsRequired();
        builder.Property(entity => entity.DestinationLocation).HasMaxLength(500).IsRequired();
        builder.Property(entity => entity.StartedAt).HasColumnType("datetime2(3)");
        builder.Property(entity => entity.ArrivedAt).HasColumnType("datetime2(3)");
        builder.Property(entity => entity.Status).HasMaxLength(30).HasDefaultValue("PLANNED");
        builder.HasIndex(entity => entity.ShipmentCode).IsUnique();
        builder.HasOne<Organization>().WithMany().HasForeignKey(entity => entity.CarrierOrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ShipmentBatchConfiguration : IEntityTypeConfiguration<ShipmentBatch>
{
    public void Configure(EntityTypeBuilder<ShipmentBatch> builder)
    {
        builder.ToTable("ShipmentBatch", table =>
            table.HasCheckConstraint(
                "CK_ShipmentBatch_Quantity",
                "[Quantity] >= 0"));
        builder.HasKey(entity => entity.ShipmentBatchId);
        builder.Property(entity => entity.Quantity).HasPrecision(18, 3);
        builder.HasIndex(entity => new { entity.ShipmentId, entity.BatchId }).IsUnique();
        builder.HasOne<Shipment>().WithMany().HasForeignKey(entity => entity.ShipmentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Batch>().WithMany().HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(entity => entity.UnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ShipmentEventConfiguration : IEntityTypeConfiguration<ShipmentEvent>
{
    public void Configure(EntityTypeBuilder<ShipmentEvent> builder)
    {
        builder.ToTable("ShipmentEvent");
        builder.HasKey(entity => entity.ShipmentEventId);
        builder.Property(entity => entity.EventType).HasMaxLength(50).IsRequired();
        builder.Property(entity => entity.EventTime).HasColumnType("datetime2(3)");
        builder.Property(entity => entity.TemperatureC).HasPrecision(8, 2);
        builder.Property(entity => entity.HumidityPercent).HasPrecision(5, 2);
        builder.Property(entity => entity.Note).HasMaxLength(2000);
        builder.HasIndex(entity => entity.TraceabilityEventId).IsUnique();
        builder.HasOne<Shipment>().WithMany().HasForeignKey(entity => entity.ShipmentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.RecordedBy)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TraceabilityEvent>().WithMany().HasForeignKey(entity => entity.TraceabilityEventId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
