using AgriTraceability.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgriTraceability.Infrastructure.Persistence.Configurations;

internal sealed class BatchQrConfiguration : IEntityTypeConfiguration<BatchQR>
{
    public void Configure(EntityTypeBuilder<BatchQR> builder)
    {
        builder.ToTable("BatchQR", table =>
            table.HasCheckConstraint(
                "CK_BatchQR_Status",
                "[Status] IN ('ACTIVE', 'INACTIVE')"));
        builder.HasKey(entity => entity.QRId);
        builder.Property(entity => entity.QRCodeValue).HasMaxLength(255).IsRequired();
        builder.Property(entity => entity.PublicPath).HasMaxLength(500).IsRequired();
        builder.Property(entity => entity.Status).HasMaxLength(30).HasDefaultValue("ACTIVE");
        builder.Property(entity => entity.CreatedAt).HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(entity => entity.BatchId).IsUnique();
        builder.HasIndex(entity => entity.QRCodeValue).IsUnique();
        builder.HasIndex(entity => entity.PublicPath).IsUnique();
        builder.HasOne<Batch>().WithOne().HasForeignKey<BatchQR>(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class PublicDataConfigConfiguration : IEntityTypeConfiguration<PublicDataConfig>
{
    public void Configure(EntityTypeBuilder<PublicDataConfig> builder)
    {
        builder.ToTable("PublicDataConfig");
        builder.HasKey(entity => entity.PublicDataConfigId);
        builder.Property(entity => entity.FieldKey).HasMaxLength(100).IsRequired();
        builder.Property(entity => entity.FieldName).HasMaxLength(255).IsRequired();
        builder.Property(entity => entity.IsActive).HasDefaultValue(true);
        builder.HasIndex(entity => entity.FieldKey).IsUnique();
    }
}

internal sealed class BatchPublicFieldConfiguration : IEntityTypeConfiguration<BatchPublicField>
{
    public void Configure(EntityTypeBuilder<BatchPublicField> builder)
    {
        builder.ToTable("BatchPublicField");
        builder.HasKey(entity => entity.BatchPublicFieldId);
        builder.Property(entity => entity.IsPublic).HasDefaultValue(false);
        builder.Property(entity => entity.ApprovedAt).HasColumnType("datetime2(3)");
        builder.HasIndex(entity => new { entity.BatchId, entity.PublicDataConfigId }).IsUnique();
        builder.HasOne<Batch>().WithMany().HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PublicDataConfig>().WithMany().HasForeignKey(entity => entity.PublicDataConfigId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.ApprovedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
