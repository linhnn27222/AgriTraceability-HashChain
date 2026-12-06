using AgriTraceability.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgriTraceability.Infrastructure.Persistence.Configurations;

internal sealed class EventTypeConfigConfiguration : IEntityTypeConfiguration<EventTypeConfig>
{
    public void Configure(EntityTypeBuilder<EventTypeConfig> builder)
    {
        builder.ToTable("EventTypeConfig");
        builder.HasKey(entity => entity.EventTypeId);
        builder.Property(entity => entity.EventTypeCode).HasMaxLength(50).IsRequired();
        builder.Property(entity => entity.EventName).HasMaxLength(255).IsRequired();
        builder.Property(entity => entity.DefaultSchemaVersion).HasMaxLength(20).HasDefaultValue("1.0");
        builder.Property(entity => entity.IsActive).HasDefaultValue(true);
        builder.HasIndex(entity => entity.EventTypeCode).IsUnique();
    }
}

internal sealed class TraceabilityEventConfiguration : IEntityTypeConfiguration<TraceabilityEvent>
{
    public void Configure(EntityTypeBuilder<TraceabilityEvent> builder)
    {
        builder.ToTable("TraceabilityEvent", table =>
            table.HasCheckConstraint("CK_TraceabilityEvent_ChainSequence", "[ChainSequence] >= 1"));
        builder.HasKey(entity => entity.EventId);
        builder.Property(entity => entity.EventTime).HasColumnType("datetime2(3)");
        builder.Property(entity => entity.SubmittedAt).HasColumnType("datetime2(3)");
        builder.Property(entity => entity.RecordedAt).HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(entity => entity.LocationText).HasMaxLength(500);
        builder.Property(entity => entity.Description).HasMaxLength(2000);
        builder.Property(entity => entity.EventData).HasColumnType("nvarchar(max)").HasDefaultValue("{}");
        builder.Property(entity => entity.PreviousHash).HasMaxLength(64).IsRequired();
        builder.Property(entity => entity.CurrentHash).HasMaxLength(64).IsRequired();
        builder.Property(entity => entity.HashAlgorithm).HasMaxLength(20).HasDefaultValue("SHA-256");
        builder.Property(entity => entity.SchemaVersion).HasMaxLength(20).IsRequired();
        builder.Property(entity => entity.CanonicalizationVersion).HasMaxLength(20).IsRequired();
        builder.HasIndex(entity => new { entity.BatchId, entity.ChainSequence }).IsUnique();
        builder.HasIndex(entity => entity.EventTypeId);
        builder.HasIndex(entity => entity.EventTime);
        builder.HasIndex(entity => entity.RecordedAt);
        builder.HasOne<Batch>().WithMany().HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<EventTypeConfig>().WithMany().HasForeignKey(entity => entity.EventTypeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.ActorId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Organization>().WithMany().HasForeignKey(entity => entity.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TransformationActivity>().WithMany().HasForeignKey(entity => entity.TransformationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class EventCorrectionConfiguration : IEntityTypeConfiguration<EventCorrection>
{
    public void Configure(EntityTypeBuilder<EventCorrection> builder)
    {
        builder.ToTable("EventCorrection");
        builder.HasKey(entity => entity.CorrectionId);
        builder.HasIndex(entity => entity.CorrectionEventId).IsUnique();
        builder.HasIndex(entity => entity.CorrectionRequestId).IsUnique();
        builder.HasOne<TraceabilityEvent>().WithMany().HasForeignKey(entity => entity.OriginalEventId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TraceabilityEvent>().WithMany().HasForeignKey(entity => entity.PriorCorrectionEventId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TraceabilityEvent>().WithMany().HasForeignKey(entity => entity.CorrectionEventId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CorrectionRequest>().WithOne().HasForeignKey<EventCorrection>(entity => entity.CorrectionRequestId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class CorrectionRequestConfiguration : IEntityTypeConfiguration<CorrectionRequest>
{
    public void Configure(EntityTypeBuilder<CorrectionRequest> builder)
    {
        builder.ToTable("CorrectionRequest", table =>
            table.HasCheckConstraint(
                "CK_CorrectionRequest_Status",
                "[Status] IN ('PENDING', 'APPROVED', 'REJECTED')"));
        builder.HasKey(entity => entity.CorrectionRequestId);
        builder.Property(entity => entity.RequestedAt).HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(entity => entity.Reason).HasMaxLength(2000).IsRequired();
        builder.Property(entity => entity.OldValuesJson).HasColumnType("nvarchar(max)").IsRequired();
        builder.Property(entity => entity.ProposedValuesJson).HasColumnType("nvarchar(max)").IsRequired();
        builder.Property(entity => entity.Status).HasMaxLength(30).HasDefaultValue("PENDING");
        builder.Property(entity => entity.ReviewedAt).HasColumnType("datetime2(3)");
        builder.Property(entity => entity.DecisionResult).HasMaxLength(30);
        builder.Property(entity => entity.DecisionOperation).HasMaxLength(20);
        builder.Property(entity => entity.RejectionReason).HasMaxLength(2000);
        builder.Property(entity => entity.ApprovalIdempotencyKey).HasMaxLength(200);
        builder.HasIndex(entity => entity.CorrectionEventId).IsUnique();
        builder.HasOne<TraceabilityEvent>().WithMany().HasForeignKey(entity => entity.OriginalEventId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TraceabilityEvent>().WithMany().HasForeignKey(entity => entity.PriorCorrectionEventId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.RequestedBy)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.ReviewedBy)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TraceabilityEvent>().WithMany().HasForeignKey(entity => entity.CorrectionEventId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class LateEventRequestConfiguration : IEntityTypeConfiguration<LateEventRequest>
{
    public void Configure(EntityTypeBuilder<LateEventRequest> builder)
    {
        builder.ToTable("LateEventRequest", table =>
            table.HasCheckConstraint(
                "CK_LateEventRequest_ApprovalStatus",
                "[ApprovalStatus] IN ('PENDING', 'APPROVED', 'REJECTED')"));
        builder.HasKey(entity => entity.LateEventRequestId);
        builder.Property(entity => entity.EventTime).HasColumnType("datetime2(3)");
        builder.Property(entity => entity.SubmittedAt).HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(entity => entity.LocationText).HasMaxLength(500);
        builder.Property(entity => entity.Description).HasMaxLength(2000);
        builder.Property(entity => entity.EventData).HasColumnType("nvarchar(max)").HasDefaultValue("{}");
        builder.Property(entity => entity.LateReason).HasMaxLength(2000).IsRequired();
        builder.Property(entity => entity.ApprovalStatus).HasMaxLength(30).HasDefaultValue("PENDING");
        builder.Property(entity => entity.ReviewedAt).HasColumnType("datetime2(3)");
        builder.Property(entity => entity.RejectionReason).HasMaxLength(2000);
        builder.Property(entity => entity.DecisionOperation).HasMaxLength(20);
        builder.Property(entity => entity.ApprovalIdempotencyKey).HasMaxLength(200);
        builder.HasIndex(entity => entity.ApprovedEventId).IsUnique();
        builder.HasOne<Batch>().WithMany().HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<EventTypeConfig>().WithMany().HasForeignKey(entity => entity.EventTypeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.SubmittedBy)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Organization>().WithMany().HasForeignKey(entity => entity.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.ReviewedBy)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TraceabilityEvent>().WithMany().HasForeignKey(entity => entity.ApprovedEventId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
