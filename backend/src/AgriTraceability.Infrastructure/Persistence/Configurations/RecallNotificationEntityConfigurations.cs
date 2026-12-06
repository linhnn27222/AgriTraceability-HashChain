using AgriTraceability.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgriTraceability.Infrastructure.Persistence.Configurations;

internal sealed class RecallScopeConfiguration : IEntityTypeConfiguration<RecallScope>
{
    public void Configure(EntityTypeBuilder<RecallScope> builder)
    {
        builder.ToTable("RecallScope");
        builder.HasKey(entity => entity.RecallScopeId);
        builder.Property(entity => entity.ScopeName).HasMaxLength(50).IsRequired();
        builder.Property(entity => entity.Description).HasMaxLength(500);
        builder.HasIndex(entity => entity.ScopeName).IsUnique();
    }
}

internal sealed class RecallConfiguration : IEntityTypeConfiguration<Recall>
{
    public void Configure(EntityTypeBuilder<Recall> builder)
    {
        builder.ToTable("Recall", table =>
            table.HasCheckConstraint(
                "CK_Recall_Status",
                "[Status] IN ('OPEN', 'IN_PROGRESS', 'CLOSED')"));
        builder.HasKey(entity => entity.RecallId);
        builder.Property(entity => entity.Reason).HasMaxLength(2000).IsRequired();
        builder.Property(entity => entity.PublicReason).HasMaxLength(2000);
        builder.Property(entity => entity.Status).HasMaxLength(30).HasDefaultValue("OPEN");
        builder.Property(entity => entity.CreatedAt).HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(entity => entity.PublicInstruction).HasMaxLength(2000);
        builder.Property(entity => entity.ApprovedAt).HasColumnType("datetime2(3)");
        builder.HasOne<RecallScope>().WithMany().HasForeignKey(entity => entity.RecallScopeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.ApprovedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class RecallBatchConfiguration : IEntityTypeConfiguration<RecallBatch>
{
    public void Configure(EntityTypeBuilder<RecallBatch> builder)
    {
        builder.ToTable("RecallBatch", table =>
        {
            table.HasCheckConstraint(
                "CK_RecallBatch_Status",
                "[Status] IN ('PENDING', 'STOPPED', 'RECALLED', 'UNDETERMINED')");
            table.HasCheckConstraint(
                "CK_RecallBatch_RecalledQuantity",
                "[RecalledQuantity] IS NULL OR [RecalledQuantity] >= 0");
        });
        builder.HasKey(entity => entity.RecallBatchId);
        builder.Property(entity => entity.Status).HasMaxLength(30).HasDefaultValue("PENDING");
        builder.Property(entity => entity.RecalledQuantity).HasPrecision(18, 3);
        builder.HasIndex(entity => new { entity.RecallId, entity.BatchId }).IsUnique();
        builder.HasOne<Recall>().WithMany().HasForeignKey(entity => entity.RecallId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Batch>().WithMany().HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(entity => entity.UnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class RecallOrganizationStatusConfiguration : IEntityTypeConfiguration<RecallOrganizationStatus>
{
    public void Configure(EntityTypeBuilder<RecallOrganizationStatus> builder)
    {
        builder.ToTable("RecallOrganizationStatus", table =>
        {
            table.HasCheckConstraint(
                "CK_RecallOrganizationStatus_Status",
                "[Status] IN ('PENDING', 'STOPPED', 'RECALLED', 'UNDETERMINED')");
            table.HasCheckConstraint(
                "CK_RecallOrganizationStatus_Quantities",
                "([StoppedQuantity] IS NULL OR [StoppedQuantity] >= 0) AND ([RecalledQuantity] IS NULL OR [RecalledQuantity] >= 0) AND ([UndeterminedQuantity] IS NULL OR [UndeterminedQuantity] >= 0)");
        });
        builder.HasKey(entity => entity.RecallOrganizationStatusId);
        builder.Property(entity => entity.Status).HasMaxLength(30).HasDefaultValue("PENDING");
        builder.Property(entity => entity.StoppedQuantity).HasPrecision(18, 3);
        builder.Property(entity => entity.RecalledQuantity).HasPrecision(18, 3);
        builder.Property(entity => entity.UndeterminedQuantity).HasPrecision(18, 3);
        builder.Property(entity => entity.UpdatedAt).HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(entity => new
        {
            entity.RecallId,
            entity.OrganizationId,
            entity.BatchId
        }).IsUnique();
        builder.HasOne<Recall>().WithMany().HasForeignKey(entity => entity.RecallId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Organization>().WithMany().HasForeignKey(entity => entity.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Batch>().WithMany().HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(entity => entity.UnitId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.UpdatedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notification");
        builder.HasKey(entity => entity.NotificationId);
        builder.Property(entity => entity.NotificationType).HasMaxLength(50).HasDefaultValue("RECALL");
        builder.Property(entity => entity.Title).HasMaxLength(255).IsRequired();
        builder.Property(entity => entity.Content).HasColumnType("nvarchar(max)").IsRequired();
        builder.Property(entity => entity.Instruction).HasMaxLength(2000);
        builder.Property(entity => entity.CreatedAt).HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(entity => entity.DeliveryStatus).HasMaxLength(30).HasDefaultValue("PERSISTED");
        builder.HasIndex(entity => entity.RecallId);
        builder.HasIndex(entity => entity.BatchId);
        builder.HasIndex(entity => entity.CreatedAt);
        builder.HasOne<Recall>().WithMany().HasForeignKey(entity => entity.RecallId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Batch>().WithMany().HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class NotificationRecipientConfiguration : IEntityTypeConfiguration<NotificationRecipient>
{
    public void Configure(EntityTypeBuilder<NotificationRecipient> builder)
    {
        builder.ToTable("NotificationRecipient", table =>
            table.HasCheckConstraint(
                "CK_NotificationRecipient_Recipient",
                "[UserId] IS NOT NULL OR [OrganizationId] IS NOT NULL"));
        builder.HasKey(entity => entity.NotificationRecipientId);
        builder.Property(entity => entity.ReadAt).HasColumnType("datetime2(3)");
        builder.Property(entity => entity.ProcessedStatus).HasMaxLength(30).HasDefaultValue("UNREAD");
        builder.Property(entity => entity.ProcessedAt).HasColumnType("datetime2(3)");
        builder.HasIndex(entity => new
        {
            entity.NotificationId,
            entity.UserId,
            entity.OrganizationId
        }).IsUnique();
        builder.HasOne<Notification>().WithMany().HasForeignKey(entity => entity.NotificationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Organization>().WithMany().HasForeignKey(entity => entity.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.ProcessedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
