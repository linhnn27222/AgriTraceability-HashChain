using AgriTraceability.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgriTraceability.Infrastructure.Persistence.Configurations;

internal sealed class TransformationActivityConfiguration : IEntityTypeConfiguration<TransformationActivity>
{
    public void Configure(EntityTypeBuilder<TransformationActivity> builder)
    {
        builder.ToTable("TransformationActivity", table =>
        {
            table.HasCheckConstraint(
                "CK_TransformationActivity_Quantities",
                "([LossQuantity] IS NULL OR [LossQuantity] >= 0) AND ([ByProductQuantity] IS NULL OR [ByProductQuantity] >= 0) AND ([SupplementaryQuantity] IS NULL OR [SupplementaryQuantity] >= 0)");
            table.HasCheckConstraint(
                "CK_TransformationActivity_CompletedAt",
                "[CompletedAt] IS NULL OR [CompletedAt] >= [StartedAt]");
            table.HasCheckConstraint(
                "CK_TransformationActivity_Status",
                "[Status] IN ('RECORDED', 'COMPLETED')");
        });
        builder.HasKey(entity => entity.TransformationId);
        builder.Property(entity => entity.StartedAt).HasColumnType("datetime2(3)");
        builder.Property(entity => entity.CompletedAt).HasColumnType("datetime2(3)");
        builder.Property(entity => entity.Description).HasMaxLength(2000);
        builder.Property(entity => entity.LossQuantity).HasPrecision(18, 3);
        builder.Property(entity => entity.ByProductQuantity).HasPrecision(18, 3);
        builder.Property(entity => entity.SupplementaryQuantity).HasPrecision(18, 3);
        builder.Property(entity => entity.Status).HasMaxLength(30).HasDefaultValue("RECORDED");
        builder.HasOne<Organization>().WithMany().HasForeignKey(entity => entity.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(entity => entity.UnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class TransformationInputConfiguration : IEntityTypeConfiguration<TransformationInput>
{
    public void Configure(EntityTypeBuilder<TransformationInput> builder)
    {
        builder.ToTable("TransformationInput", table =>
            table.HasCheckConstraint(
                "CK_TransformationInput_UsedQuantity",
                "[UsedQuantity] > 0"));
        builder.HasKey(entity => entity.TransformationInputId);
        builder.Property(entity => entity.UsedQuantity).HasPrecision(18, 3);
        builder.HasIndex(entity => new { entity.TransformationId, entity.BatchId }).IsUnique();
        builder.HasOne<TransformationActivity>().WithMany().HasForeignKey(entity => entity.TransformationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Batch>().WithMany().HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(entity => entity.UnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class TransformationOutputConfiguration : IEntityTypeConfiguration<TransformationOutput>
{
    public void Configure(EntityTypeBuilder<TransformationOutput> builder)
    {
        builder.ToTable("TransformationOutput", table =>
            table.HasCheckConstraint(
                "CK_TransformationOutput_ProducedQuantity",
                "[ProducedQuantity] > 0"));
        builder.HasKey(entity => entity.TransformationOutputId);
        builder.Property(entity => entity.ProducedQuantity).HasPrecision(18, 3);
        builder.Property(entity => entity.OutputType).HasMaxLength(50).HasDefaultValue("FINISHED_GOOD");
        builder.HasIndex(entity => new { entity.TransformationId, entity.BatchId }).IsUnique();
        builder.HasIndex(entity => entity.BatchCreatedEventId).IsUnique();
        builder.HasIndex(entity => entity.ProcessedEventId).IsUnique();
        builder.HasOne<TransformationActivity>().WithMany().HasForeignKey(entity => entity.TransformationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Batch>().WithMany().HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(entity => entity.UnitId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TraceabilityEvent>().WithMany().HasForeignKey(entity => entity.BatchCreatedEventId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TraceabilityEvent>().WithMany().HasForeignKey(entity => entity.ProcessedEventId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class TransformationAllocationConfiguration : IEntityTypeConfiguration<TransformationAllocation>
{
    public void Configure(EntityTypeBuilder<TransformationAllocation> builder)
    {
        builder.ToTable("TransformationAllocation", table =>
            table.HasCheckConstraint(
                "CK_TransformationAllocation_AllocatedQuantity",
                "[AllocatedQuantity] >= 0"));
        builder.HasKey(entity => entity.AllocationId);
        builder.Property(entity => entity.AllocatedQuantity).HasPrecision(18, 3);
        builder.Property(entity => entity.AllocationMethod).HasMaxLength(100);
        builder.HasIndex(entity => new { entity.TransformationInputId, entity.TransformationOutputId }).IsUnique();
        builder.HasOne<TransformationInput>().WithMany().HasForeignKey(entity => entity.TransformationInputId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TransformationOutput>().WithMany().HasForeignKey(entity => entity.TransformationOutputId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(entity => entity.UnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
