using AgriTraceability.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgriTraceability.Infrastructure.Persistence.Configurations;

internal sealed class CheckpointMirrorConfiguration : IEntityTypeConfiguration<CheckpointMirror>
{
    public void Configure(EntityTypeBuilder<CheckpointMirror> builder)
    {
        builder.ToTable("CheckpointMirror", table =>
        {
            table.HasCheckConstraint(
                "CK_CheckpointMirror_ChainSequence",
                "[ChainSequence] >= 1");
            table.HasCheckConstraint(
                "CK_CheckpointMirror_VerificationStatus",
                "[VerificationStatus] = 'VALID'");
            table.HasCheckConstraint(
                "CK_CheckpointMirror_MirrorStatus",
                "[MirrorStatus] IN ('SYNCED', 'RECONCILIATION_REQUIRED')");
        });
        builder.HasKey(entity => entity.CheckpointId);
        builder.Property(entity => entity.CheckpointHash).HasMaxLength(64).IsRequired();
        builder.Property(entity => entity.CreatedAt).HasColumnType("datetime2(3)");
        builder.Property(entity => entity.VerificationStatus).HasMaxLength(30).HasDefaultValue("VALID");
        builder.Property(entity => entity.ObjectKey).HasMaxLength(500).IsRequired();
        builder.Property(entity => entity.MirrorStatus).HasMaxLength(30).HasDefaultValue("SYNCED");
        builder.HasIndex(entity => new
        {
            entity.BatchId,
            entity.ChainSequence,
            entity.CheckpointHash
        }).IsUnique();
        builder.HasOne<Batch>().WithMany().HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class VerificationHistoryConfiguration : IEntityTypeConfiguration<VerificationHistory>
{
    public void Configure(EntityTypeBuilder<VerificationHistory> builder)
    {
        builder.ToTable("VerificationHistory", table =>
        {
            table.HasCheckConstraint(
                "CK_VerificationHistory_Status",
                "[Status] IN ('VALID', 'INVALID', 'UNABLE_TO_VERIFY')");
            table.HasCheckConstraint(
                "CK_VerificationHistory_Scope",
                "[ScopeEndSequence] >= [ScopeStartSequence]");
        });
        builder.HasKey(entity => entity.VerificationId);
        builder.Property(entity => entity.VerifiedAt).HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(entity => entity.Status).HasMaxLength(30).IsRequired();
        builder.Property(entity => entity.ScopeStartSequence).HasDefaultValue(1L);
        builder.Property(entity => entity.FailureLocation).HasMaxLength(255);
        builder.Property(entity => entity.Details).HasColumnType("nvarchar(max)");
        builder.HasOne<Batch>().WithMany().HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.RequestedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class RecoveryOperationConfiguration : IEntityTypeConfiguration<RecoveryOperation>
{
    public void Configure(EntityTypeBuilder<RecoveryOperation> builder)
    {
        builder.ToTable("RecoveryOperation", table =>
            table.HasCheckConstraint(
                "CK_RecoveryOperation_Status",
                "[RecoveryStatus] IN ('STARTED', 'RESTORING', 'VERIFYING', 'SUCCEEDED', 'FAILED')"));
        builder.HasKey(entity => entity.RecoveryOperationId);
        builder.Property(entity => entity.BackupReference).HasMaxLength(500).IsRequired();
        builder.Property(entity => entity.StartedAt).HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(entity => entity.CompletedAt).HasColumnType("datetime2(3)");
        builder.Property(entity => entity.RecoveryStatus).HasMaxLength(30).HasDefaultValue("STARTED");
        builder.Property(entity => entity.VerificationStatus).HasMaxLength(30);
        builder.Property(entity => entity.VerificationDetails).HasColumnType("nvarchar(max)");
        builder.Property(entity => entity.FailureReason).HasMaxLength(2000);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.InitiatedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
{
    public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
    {
        builder.ToTable("IdempotencyRecord", table =>
            table.HasCheckConstraint(
                "CK_IdempotencyRecord_Status",
                "[Status] IN ('IN_PROGRESS', 'COMPLETED', 'FAILED')"));
        builder.HasKey(entity => entity.IdempotencyRecordId);
        builder.Property(entity => entity.OperationScope).HasMaxLength(200).IsRequired();
        builder.Property(entity => entity.IdempotencyKey).HasMaxLength(200).IsRequired();
        builder.Property(entity => entity.RequestFingerprint).HasMaxLength(64).IsRequired();
        builder.Property(entity => entity.Status).HasMaxLength(20).HasDefaultValue("IN_PROGRESS").IsRequired();
        builder.Property(entity => entity.ResponseStatusCode).HasColumnType("smallint");
        builder.Property(entity => entity.ResponseBody).HasColumnType("nvarchar(max)");
        builder.Property(entity => entity.CreatedAt).HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(entity => entity.FinalizedAt).HasColumnType("datetime2(3)");
        builder.Property(entity => entity.ExpiresAt).HasColumnType("datetime2(3)");
        builder.HasIndex(entity => new
        {
            entity.ActorId,
            entity.OrganizationId,
            entity.OperationScope,
            entity.IdempotencyKey
        }).IsUnique();
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.ActorId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Organization>().WithMany().HasForeignKey(entity => entity.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLog");
        builder.HasKey(entity => entity.AuditLogId);
        builder.Property(entity => entity.ActionCode).HasMaxLength(100).IsRequired();
        builder.Property(entity => entity.EntityName).HasMaxLength(100);
        builder.Property(entity => entity.EntityId).HasMaxLength(100);
        builder.Property(entity => entity.ActionTime).HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(entity => entity.IpAddress).HasMaxLength(45);
        builder.Property(entity => entity.Details).HasColumnType("nvarchar(max)");
        builder.HasIndex(entity => entity.ActionTime);
        builder.HasIndex(entity => entity.UserId);
        builder.HasIndex(entity => entity.OrganizationId);
        builder.HasIndex(entity => entity.ActionCode);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Organization>().WithMany().HasForeignKey(entity => entity.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class QualityInspectionConfiguration : IEntityTypeConfiguration<QualityInspection>
{
    public void Configure(EntityTypeBuilder<QualityInspection> builder)
    {
        builder.ToTable("QualityInspection", table =>
            table.HasCheckConstraint(
                "CK_QualityInspection_ResultStatus",
                "[ResultStatus] IN ('PENDING', 'PASSED', 'FAILED', 'PENDING_ACTION')"));
        builder.HasKey(entity => entity.InspectionId);
        builder.Property(entity => entity.InspectionTime).HasColumnType("datetime2(3)");
        builder.Property(entity => entity.CriteriaName).HasMaxLength(255).IsRequired();
        builder.Property(entity => entity.ResultStatus).HasMaxLength(30).IsRequired();
        builder.Property(entity => entity.ResultDescription).HasMaxLength(2000);
        builder.Property(entity => entity.EvidenceReference).HasMaxLength(1000);
        builder.HasIndex(entity => entity.EventId).IsUnique();
        builder.HasOne<Batch>().WithMany().HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TraceabilityEvent>().WithOne()
            .HasForeignKey<QualityInspection>(entity => entity.EventId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(entity => entity.InspectorUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
