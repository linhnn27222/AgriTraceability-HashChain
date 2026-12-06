using AgriTraceability.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AgriTraceability.Infrastructure.Persistence.Context;

public sealed class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<OrganizationMember> OrganizationMembers => Set<OrganizationMember>();
    public DbSet<UserOrganizationRole> UserOrganizationRoles => Set<UserOrganizationRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<UnitOfMeasure> UnitsOfMeasure => Set<UnitOfMeasure>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Farm> Farms => Set<Farm>();
    public DbSet<Batch> Batches => Set<Batch>();
    public DbSet<BatchCustodyBalance> BatchCustodyBalances => Set<BatchCustodyBalance>();
    public DbSet<TransferReservation> TransferReservations => Set<TransferReservation>();
    public DbSet<EventTypeConfig> EventTypeConfigs => Set<EventTypeConfig>();
    public DbSet<TraceabilityEvent> TraceabilityEvents => Set<TraceabilityEvent>();
    public DbSet<EventCorrection> EventCorrections => Set<EventCorrection>();
    public DbSet<CorrectionRequest> CorrectionRequests => Set<CorrectionRequest>();
    public DbSet<LateEventRequest> LateEventRequests => Set<LateEventRequest>();
    public DbSet<TransferRequest> TransferRequests => Set<TransferRequest>();
    public DbSet<TransferLine> TransferLines => Set<TransferLine>();
    public DbSet<TransferReceipt> TransferReceipts => Set<TransferReceipt>();
    public DbSet<QualityInspection> QualityInspections => Set<QualityInspection>();
    public DbSet<TransformationActivity> TransformationActivities => Set<TransformationActivity>();
    public DbSet<TransformationInput> TransformationInputs => Set<TransformationInput>();
    public DbSet<TransformationOutput> TransformationOutputs => Set<TransformationOutput>();
    public DbSet<TransformationAllocation> TransformationAllocations => Set<TransformationAllocation>();
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<ShipmentBatch> ShipmentBatches => Set<ShipmentBatch>();
    public DbSet<ShipmentEvent> ShipmentEvents => Set<ShipmentEvent>();
    public DbSet<BatchQR> BatchQrs => Set<BatchQR>();
    public DbSet<PublicDataConfig> PublicDataConfigs => Set<PublicDataConfig>();
    public DbSet<BatchPublicField> BatchPublicFields => Set<BatchPublicField>();
    public DbSet<RecallScope> RecallScopes => Set<RecallScope>();
    public DbSet<Recall> Recalls => Set<Recall>();
    public DbSet<RecallBatch> RecallBatches => Set<RecallBatch>();
    public DbSet<RecallOrganizationStatus> RecallOrganizationStatuses => Set<RecallOrganizationStatus>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationRecipient> NotificationRecipients => Set<NotificationRecipient>();
    public DbSet<CheckpointMirror> CheckpointMirrors => Set<CheckpointMirror>();
    public DbSet<VerificationHistory> VerificationHistories => Set<VerificationHistory>();
    public DbSet<RecoveryOperation> RecoveryOperations => Set<RecoveryOperation>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
