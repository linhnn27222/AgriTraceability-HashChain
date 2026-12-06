using AgriTraceability.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgriTraceability.Infrastructure.Persistence.Configurations;

internal sealed class ProductCategoryConfiguration : IEntityTypeConfiguration<ProductCategory>
{
    public void Configure(EntityTypeBuilder<ProductCategory> builder)
    {
        builder.ToTable("ProductCategory", table =>
            table.HasCheckConstraint(
                "CK_ProductCategory_Status",
                "[Status] IN ('ACTIVE', 'INACTIVE')"));
        builder.HasKey(entity => entity.CategoryId);
        builder.Property(entity => entity.CategoryCode).HasMaxLength(50).IsRequired();
        builder.Property(entity => entity.CategoryName).HasMaxLength(255).IsRequired();
        builder.Property(entity => entity.GroupName).HasMaxLength(100).IsRequired();
        builder.Property(entity => entity.Description).HasMaxLength(1000);
        builder.Property(entity => entity.Status).HasMaxLength(30).HasDefaultValue("ACTIVE");
        builder.HasIndex(entity => entity.CategoryCode).IsUnique();
        builder.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(entity => entity.DefaultUnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class UnitOfMeasureConfiguration : IEntityTypeConfiguration<UnitOfMeasure>
{
    public void Configure(EntityTypeBuilder<UnitOfMeasure> builder)
    {
        builder.ToTable("UnitOfMeasure", table =>
            table.HasCheckConstraint(
                "CK_UnitOfMeasure_DecimalPrecision",
                "[DecimalPrecision] BETWEEN 0 AND 3"));
        builder.HasKey(entity => entity.UnitId);
        builder.Property(entity => entity.UnitCode).HasMaxLength(30).IsRequired();
        builder.Property(entity => entity.UnitName).HasMaxLength(100).IsRequired();
        builder.Property(entity => entity.DecimalPrecision).HasDefaultValue((byte)3);
        builder.HasIndex(entity => entity.UnitCode).IsUnique();
    }
}

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Product", table =>
            table.HasCheckConstraint(
                "CK_Product_Status",
                "[Status] IN ('ACTIVE', 'INACTIVE')"));
        builder.HasKey(entity => entity.ProductId);
        builder.Property(entity => entity.ProductCode).HasMaxLength(50).IsRequired();
        builder.Property(entity => entity.ProductName).HasMaxLength(255).IsRequired();
        builder.Property(entity => entity.Variety).HasMaxLength(255);
        builder.Property(entity => entity.Description).HasMaxLength(2000);
        builder.Property(entity => entity.OriginText).HasMaxLength(255);
        builder.Property(entity => entity.Status).HasMaxLength(30).HasDefaultValue("ACTIVE");
        builder.HasIndex(entity => entity.ProductCode).IsUnique();
        builder.HasOne<ProductCategory>().WithMany().HasForeignKey(entity => entity.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(entity => entity.UnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class FarmConfiguration : IEntityTypeConfiguration<Farm>
{
    public void Configure(EntityTypeBuilder<Farm> builder)
    {
        builder.ToTable("Farm", table =>
        {
            table.HasCheckConstraint(
                "CK_Farm_AreaValue",
                "[AreaValue] IS NULL OR [AreaValue] >= 0");
            table.HasCheckConstraint(
                "CK_Farm_Status",
                "[Status] IN ('ACTIVE', 'INACTIVE')");
        });
        builder.HasKey(entity => entity.FarmId);
        builder.Property(entity => entity.FarmCode).HasMaxLength(50).IsRequired();
        builder.Property(entity => entity.FarmName).HasMaxLength(255).IsRequired();
        builder.Property(entity => entity.AddressText).HasMaxLength(500);
        builder.Property(entity => entity.ProvinceOrRegion).HasMaxLength(255);
        builder.Property(entity => entity.AreaValue).HasPrecision(18, 3);
        builder.Property(entity => entity.Description).HasMaxLength(2000);
        builder.Property(entity => entity.Status).HasMaxLength(30).HasDefaultValue("ACTIVE");
        builder.HasIndex(entity => entity.FarmCode).IsUnique();
        builder.HasOne<Organization>().WithMany().HasForeignKey(entity => entity.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(entity => entity.AreaUnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class BatchConfiguration : IEntityTypeConfiguration<Batch>
{
    public void Configure(EntityTypeBuilder<Batch> builder)
    {
        builder.ToTable("Batch", table =>
        {
            table.HasCheckConstraint("CK_Batch_InitialQuantity", "[InitialQuantity] >= 0");
            table.HasCheckConstraint(
                "CK_Batch_VerificationStatus",
                "[VerificationStatus] IN ('UNVERIFIED', 'VALID', 'INVALID', 'UNABLE_TO_VERIFY')");
            table.HasCheckConstraint(
                "CK_Batch_RecallStatus",
                "[RecallStatus] IN ('NONE', 'WARNING', 'RECALLED')");
        });
        builder.HasKey(entity => entity.BatchId);
        builder.Property(entity => entity.BatchCode).HasMaxLength(80).IsRequired();
        builder.Property(entity => entity.HarvestDate).HasColumnType("datetime2(3)");
        builder.Property(entity => entity.InitialQuantity).HasPrecision(18, 3);
        builder.Property(entity => entity.LifecycleStatus).HasMaxLength(50).HasDefaultValue("PRODUCED");
        builder.Property(entity => entity.VerificationStatus).HasMaxLength(30).HasDefaultValue("UNVERIFIED");
        builder.Property(entity => entity.RecallStatus).HasMaxLength(30).HasDefaultValue("NONE");
        builder.Property(entity => entity.CreatedAt).HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(entity => entity.UpdatedAt).HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(entity => entity.BatchCode).IsUnique();
        builder.HasIndex(entity => new { entity.ProductId, entity.LifecycleStatus });
        builder.HasIndex(entity => new { entity.OrganizationId, entity.LifecycleStatus });
        builder.HasIndex(entity => entity.VerificationStatus);
        builder.HasIndex(entity => entity.CreatedAt);
        builder.HasOne<Product>().WithMany().HasForeignKey(entity => entity.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Farm>().WithMany().HasForeignKey(entity => entity.FarmId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Organization>().WithMany().HasForeignKey(entity => entity.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(entity => entity.UnitId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class BatchCustodyBalanceConfiguration : IEntityTypeConfiguration<BatchCustodyBalance>
{
    public void Configure(EntityTypeBuilder<BatchCustodyBalance> builder)
    {
        builder.ToTable("BatchCustodyBalance", table =>
        {
            table.HasCheckConstraint(
                "CK_BatchCustodyBalance_Quantity",
                "[Quantity] >= 0 AND [ReservedQuantity] >= 0 AND [ReservedQuantity] <= [Quantity] AND [InProcessQuantity] >= 0");
        });
        builder.HasKey(entity => entity.BatchCustodyBalanceId);
        builder.Property(entity => entity.Quantity).HasPrecision(18, 3).HasDefaultValue(0m);
        builder.Property(entity => entity.ReservedQuantity).HasPrecision(18, 3).HasDefaultValue(0m);
        builder.Property(entity => entity.InProcessQuantity).HasPrecision(18, 3).HasDefaultValue(0m);
        builder.Property(entity => entity.UpdatedAt).HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(entity => new { entity.BatchId, entity.OrganizationId }).IsUnique();
        builder.HasOne<Batch>().WithMany().HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Organization>().WithMany().HasForeignKey(entity => entity.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(entity => entity.UnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
