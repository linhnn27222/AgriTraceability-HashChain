using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgriTraceability.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EventTypeConfig",
                columns: table => new
                {
                    EventTypeId = table.Column<short>(type: "smallint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EventTypeCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EventName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    DefaultSchemaVersion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "1.0"),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventTypeConfig", x => x.EventTypeId);
                });

            migrationBuilder.CreateTable(
                name: "Organization",
                columns: table => new
                {
                    OrganizationId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrganizationCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    OrganizationName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    OrganizationType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    AddressText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ContactInfo = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "ACTIVE"),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Organization", x => x.OrganizationId);
                    table.CheckConstraint("CK_Organization_Status", "[Status] IN ('ACTIVE', 'INACTIVE', 'SUSPENDED')");
                });

            migrationBuilder.CreateTable(
                name: "Permission",
                columns: table => new
                {
                    PermissionId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PermissionCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PermissionName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Permission", x => x.PermissionId);
                });

            migrationBuilder.CreateTable(
                name: "PublicDataConfig",
                columns: table => new
                {
                    PublicDataConfigId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FieldKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FieldName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    IsPublicByDefault = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PublicDataConfig", x => x.PublicDataConfigId);
                });

            migrationBuilder.CreateTable(
                name: "RecallScope",
                columns: table => new
                {
                    RecallScopeId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ScopeName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecallScope", x => x.RecallScopeId);
                });

            migrationBuilder.CreateTable(
                name: "Role",
                columns: table => new
                {
                    RoleId = table.Column<short>(type: "smallint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsSystemRole = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Role", x => x.RoleId);
                    table.CheckConstraint("CK_Role_RoleName", "[RoleName] IN ('Administrator', 'Producer', 'Processor', 'Distributor', 'Retailer', 'Consumer')");
                });

            migrationBuilder.CreateTable(
                name: "UnitOfMeasure",
                columns: table => new
                {
                    UnitId = table.Column<short>(type: "smallint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UnitCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    UnitName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DecimalPrecision = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)3)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UnitOfMeasure", x => x.UnitId);
                    table.CheckConstraint("CK_UnitOfMeasure_DecimalPrecision", "[DecimalPrecision] BETWEEN 0 AND 6");
                });

            migrationBuilder.CreateTable(
                name: "UserAccount",
                columns: table => new
                {
                    UserId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Email = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Username = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    FullName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "ACTIVE"),
                    LastLoginAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserAccount", x => x.UserId);
                    table.CheckConstraint("CK_UserAccount_Status", "[Status] IN ('ACTIVE', 'INACTIVE', 'LOCKED')");
                });

            migrationBuilder.CreateTable(
                name: "RolePermission",
                columns: table => new
                {
                    RoleId = table.Column<short>(type: "smallint", nullable: false),
                    PermissionId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RolePermission", x => new { x.RoleId, x.PermissionId });
                    table.ForeignKey(
                        name: "FK_RolePermission_Permission_PermissionId",
                        column: x => x.PermissionId,
                        principalTable: "Permission",
                        principalColumn: "PermissionId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RolePermission_Role_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Role",
                        principalColumn: "RoleId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Farm",
                columns: table => new
                {
                    FarmId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FarmCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    FarmName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    OrganizationId = table.Column<long>(type: "bigint", nullable: false),
                    AddressText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ProvinceOrRegion = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    AreaValue = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    AreaUnitId = table.Column<short>(type: "smallint", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "ACTIVE")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Farm", x => x.FarmId);
                    table.CheckConstraint("CK_Farm_AreaValue", "[AreaValue] IS NULL OR [AreaValue] >= 0");
                    table.CheckConstraint("CK_Farm_Status", "[Status] IN ('ACTIVE', 'INACTIVE')");
                    table.ForeignKey(
                        name: "FK_Farm_Organization_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organization",
                        principalColumn: "OrganizationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Farm_UnitOfMeasure_AreaUnitId",
                        column: x => x.AreaUnitId,
                        principalTable: "UnitOfMeasure",
                        principalColumn: "UnitId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductCategory",
                columns: table => new
                {
                    CategoryId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CategoryCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CategoryName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    GroupName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DefaultUnitId = table.Column<short>(type: "smallint", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "ACTIVE")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductCategory", x => x.CategoryId);
                    table.CheckConstraint("CK_ProductCategory_Status", "[Status] IN ('ACTIVE', 'INACTIVE')");
                    table.ForeignKey(
                        name: "FK_ProductCategory_UnitOfMeasure_DefaultUnitId",
                        column: x => x.DefaultUnitId,
                        principalTable: "UnitOfMeasure",
                        principalColumn: "UnitId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TransformationActivity",
                columns: table => new
                {
                    TransformationId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrganizationId = table.Column<long>(type: "bigint", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    LossQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    ByProductQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    SupplementaryQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    UnitId = table.Column<short>(type: "smallint", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "RECORDED")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransformationActivity", x => x.TransformationId);
                    table.CheckConstraint("CK_TransformationActivity_CompletedAt", "[CompletedAt] IS NULL OR [CompletedAt] >= [StartedAt]");
                    table.CheckConstraint("CK_TransformationActivity_Quantities", "([LossQuantity] IS NULL OR [LossQuantity] >= 0) AND ([ByProductQuantity] IS NULL OR [ByProductQuantity] >= 0) AND ([SupplementaryQuantity] IS NULL OR [SupplementaryQuantity] >= 0)");
                    table.CheckConstraint("CK_TransformationActivity_Status", "[Status] IN ('RECORDED', 'COMPLETED')");
                    table.ForeignKey(
                        name: "FK_TransformationActivity_Organization_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organization",
                        principalColumn: "OrganizationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransformationActivity_UnitOfMeasure_UnitId",
                        column: x => x.UnitId,
                        principalTable: "UnitOfMeasure",
                        principalColumn: "UnitId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AuditLog",
                columns: table => new
                {
                    AuditLogId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<long>(type: "bigint", nullable: true),
                    OrganizationId = table.Column<long>(type: "bigint", nullable: true),
                    ActionCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EntityName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    EntityId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ActionTime = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    IpAddress = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    Details = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLog", x => x.AuditLogId);
                    table.ForeignKey(
                        name: "FK_AuditLog_Organization_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organization",
                        principalColumn: "OrganizationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AuditLog_UserAccount_UserId",
                        column: x => x.UserId,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrganizationMember",
                columns: table => new
                {
                    OrganizationMemberId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrganizationId = table.Column<long>(type: "bigint", nullable: false),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    MemberStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "ACTIVE"),
                    JoinedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrganizationMember", x => x.OrganizationMemberId);
                    table.CheckConstraint("CK_OrganizationMember_MemberStatus", "[MemberStatus] IN ('ACTIVE', 'INACTIVE')");
                    table.ForeignKey(
                        name: "FK_OrganizationMember_Organization_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organization",
                        principalColumn: "OrganizationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrganizationMember_UserAccount_UserId",
                        column: x => x.UserId,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Recall",
                columns: table => new
                {
                    RecallId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecallScopeId = table.Column<long>(type: "bigint", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    PublicReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "OPEN"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    PublicInstruction = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ApprovedBy = table.Column<long>(type: "bigint", nullable: true),
                    ApprovedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Recall", x => x.RecallId);
                    table.CheckConstraint("CK_Recall_Status", "[Status] IN ('OPEN', 'IN_PROGRESS', 'CLOSED')");
                    table.ForeignKey(
                        name: "FK_Recall_RecallScope_RecallScopeId",
                        column: x => x.RecallScopeId,
                        principalTable: "RecallScope",
                        principalColumn: "RecallScopeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Recall_UserAccount_ApprovedBy",
                        column: x => x.ApprovedBy,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Recall_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RecoveryOperation",
                columns: table => new
                {
                    RecoveryOperationId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BackupReference = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    InitiatedBy = table.Column<long>(type: "bigint", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CompletedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    RecoveryStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "STARTED"),
                    VerificationStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    ComparedCheckpointId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VerificationDetails = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FailureReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecoveryOperation", x => x.RecoveryOperationId);
                    table.CheckConstraint("CK_RecoveryOperation_Status", "[RecoveryStatus] IN ('STARTED', 'RESTORING', 'VERIFYING', 'SUCCEEDED', 'FAILED')");
                    table.ForeignKey(
                        name: "FK_RecoveryOperation_UserAccount_InitiatedBy",
                        column: x => x.InitiatedBy,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RefreshToken",
                columns: table => new
                {
                    RefreshTokenId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    IssuedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ReplacedByTokenId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshToken", x => x.RefreshTokenId);
                    table.CheckConstraint("CK_RefreshToken_ExpiresAt", "[ExpiresAt] > [IssuedAt]");
                    table.ForeignKey(
                        name: "FK_RefreshToken_RefreshToken_ReplacedByTokenId",
                        column: x => x.ReplacedByTokenId,
                        principalTable: "RefreshToken",
                        principalColumn: "RefreshTokenId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RefreshToken_UserAccount_UserId",
                        column: x => x.UserId,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Shipment",
                columns: table => new
                {
                    ShipmentId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ShipmentCode = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    CarrierOrganizationId = table.Column<long>(type: "bigint", nullable: false),
                    OriginLocation = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DestinationLocation = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ArrivedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "PLANNED"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Shipment", x => x.ShipmentId);
                    table.CheckConstraint("CK_Shipment_ArrivedAt", "[ArrivedAt] IS NULL OR [StartedAt] IS NULL OR [ArrivedAt] >= [StartedAt]");
                    table.CheckConstraint("CK_Shipment_Status", "[Status] IN ('PLANNED', 'IN_TRANSIT', 'ARRIVED', 'DELIVERED')");
                    table.ForeignKey(
                        name: "FK_Shipment_Organization_CarrierOrganizationId",
                        column: x => x.CarrierOrganizationId,
                        principalTable: "Organization",
                        principalColumn: "OrganizationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Shipment_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TransferRequest",
                columns: table => new
                {
                    TransferRequestId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SenderOrganizationId = table.Column<long>(type: "bigint", nullable: false),
                    ReceiverOrganizationId = table.Column<long>(type: "bigint", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    TransferTime = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    LocationText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransferRequest", x => x.TransferRequestId);
                    table.CheckConstraint("CK_TransferRequest_Organizations", "[SenderOrganizationId] <> [ReceiverOrganizationId]");
                    table.ForeignKey(
                        name: "FK_TransferRequest_Organization_ReceiverOrganizationId",
                        column: x => x.ReceiverOrganizationId,
                        principalTable: "Organization",
                        principalColumn: "OrganizationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferRequest_Organization_SenderOrganizationId",
                        column: x => x.SenderOrganizationId,
                        principalTable: "Organization",
                        principalColumn: "OrganizationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferRequest_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UserOrganizationRole",
                columns: table => new
                {
                    UserOrganizationRoleId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrganizationId = table.Column<long>(type: "bigint", nullable: false),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    RoleId = table.Column<short>(type: "smallint", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    GrantedBy = table.Column<long>(type: "bigint", nullable: false),
                    GrantedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserOrganizationRole", x => x.UserOrganizationRoleId);
                    table.ForeignKey(
                        name: "FK_UserOrganizationRole_Organization_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organization",
                        principalColumn: "OrganizationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserOrganizationRole_Role_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Role",
                        principalColumn: "RoleId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserOrganizationRole_UserAccount_GrantedBy",
                        column: x => x.GrantedBy,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserOrganizationRole_UserAccount_UserId",
                        column: x => x.UserId,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Product",
                columns: table => new
                {
                    ProductId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ProductName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    CategoryId = table.Column<long>(type: "bigint", nullable: false),
                    Variety = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    OriginText = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    UnitId = table.Column<short>(type: "smallint", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "ACTIVE")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Product", x => x.ProductId);
                    table.CheckConstraint("CK_Product_Status", "[Status] IN ('ACTIVE', 'INACTIVE')");
                    table.ForeignKey(
                        name: "FK_Product_ProductCategory_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "ProductCategory",
                        principalColumn: "CategoryId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Product_UnitOfMeasure_UnitId",
                        column: x => x.UnitId,
                        principalTable: "UnitOfMeasure",
                        principalColumn: "UnitId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Batch",
                columns: table => new
                {
                    BatchId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BatchCode = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ProductId = table.Column<long>(type: "bigint", nullable: false),
                    FarmId = table.Column<long>(type: "bigint", nullable: false),
                    OrganizationId = table.Column<long>(type: "bigint", nullable: false),
                    HarvestDate = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    InitialQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitId = table.Column<short>(type: "smallint", nullable: false),
                    LifecycleStatus = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "PRODUCED"),
                    VerificationStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "UNVERIFIED"),
                    RecallStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "NONE"),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Batch", x => x.BatchId);
                    table.CheckConstraint("CK_Batch_InitialQuantity", "[InitialQuantity] >= 0");
                    table.CheckConstraint("CK_Batch_RecallStatus", "[RecallStatus] IN ('NONE', 'WARNING', 'RECALLED')");
                    table.CheckConstraint("CK_Batch_VerificationStatus", "[VerificationStatus] IN ('UNVERIFIED', 'VALID', 'INVALID', 'UNABLE_TO_VERIFY')");
                    table.ForeignKey(
                        name: "FK_Batch_Farm_FarmId",
                        column: x => x.FarmId,
                        principalTable: "Farm",
                        principalColumn: "FarmId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Batch_Organization_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organization",
                        principalColumn: "OrganizationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Batch_Product_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Product",
                        principalColumn: "ProductId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Batch_UnitOfMeasure_UnitId",
                        column: x => x.UnitId,
                        principalTable: "UnitOfMeasure",
                        principalColumn: "UnitId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Batch_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BatchCustodyBalance",
                columns: table => new
                {
                    BatchCustodyBalanceId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BatchId = table.Column<long>(type: "bigint", nullable: false),
                    OrganizationId = table.Column<long>(type: "bigint", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false, defaultValue: 0m),
                    ReservedQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false, defaultValue: 0m),
                    InProcessQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false, defaultValue: 0m),
                    UnitId = table.Column<short>(type: "smallint", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BatchCustodyBalance", x => x.BatchCustodyBalanceId);
                    table.CheckConstraint("CK_BatchCustodyBalance_Quantity", "[Quantity] >= 0 AND [ReservedQuantity] >= 0 AND [ReservedQuantity] <= [Quantity] AND [InProcessQuantity] >= 0");
                    table.ForeignKey(
                        name: "FK_BatchCustodyBalance_Batch_BatchId",
                        column: x => x.BatchId,
                        principalTable: "Batch",
                        principalColumn: "BatchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BatchCustodyBalance_Organization_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organization",
                        principalColumn: "OrganizationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BatchCustodyBalance_UnitOfMeasure_UnitId",
                        column: x => x.UnitId,
                        principalTable: "UnitOfMeasure",
                        principalColumn: "UnitId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BatchPublicField",
                columns: table => new
                {
                    BatchPublicFieldId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BatchId = table.Column<long>(type: "bigint", nullable: false),
                    PublicDataConfigId = table.Column<long>(type: "bigint", nullable: false),
                    IsPublic = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    ApprovedBy = table.Column<long>(type: "bigint", nullable: true),
                    ApprovedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BatchPublicField", x => x.BatchPublicFieldId);
                    table.ForeignKey(
                        name: "FK_BatchPublicField_Batch_BatchId",
                        column: x => x.BatchId,
                        principalTable: "Batch",
                        principalColumn: "BatchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BatchPublicField_PublicDataConfig_PublicDataConfigId",
                        column: x => x.PublicDataConfigId,
                        principalTable: "PublicDataConfig",
                        principalColumn: "PublicDataConfigId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BatchPublicField_UserAccount_ApprovedBy",
                        column: x => x.ApprovedBy,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BatchQR",
                columns: table => new
                {
                    QRId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BatchId = table.Column<long>(type: "bigint", nullable: false),
                    QRCodeValue = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    PublicPath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "ACTIVE"),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BatchQR", x => x.QRId);
                    table.CheckConstraint("CK_BatchQR_Status", "[Status] IN ('ACTIVE', 'INACTIVE')");
                    table.ForeignKey(
                        name: "FK_BatchQR_Batch_BatchId",
                        column: x => x.BatchId,
                        principalTable: "Batch",
                        principalColumn: "BatchId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CheckpointMirror",
                columns: table => new
                {
                    CheckpointId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BatchId = table.Column<long>(type: "bigint", nullable: false),
                    ChainSequence = table.Column<long>(type: "bigint", nullable: false),
                    CheckpointHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    VerificationStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "VALID"),
                    ObjectKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    MirrorStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "SYNCED")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CheckpointMirror", x => x.CheckpointId);
                    table.CheckConstraint("CK_CheckpointMirror_ChainSequence", "[ChainSequence] >= 1");
                    table.CheckConstraint("CK_CheckpointMirror_MirrorStatus", "[MirrorStatus] IN ('SYNCED', 'RECONCILIATION_REQUIRED')");
                    table.CheckConstraint("CK_CheckpointMirror_VerificationStatus", "[VerificationStatus] = 'VALID'");
                    table.ForeignKey(
                        name: "FK_CheckpointMirror_Batch_BatchId",
                        column: x => x.BatchId,
                        principalTable: "Batch",
                        principalColumn: "BatchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CheckpointMirror_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Notification",
                columns: table => new
                {
                    NotificationId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecallId = table.Column<long>(type: "bigint", nullable: false),
                    BatchId = table.Column<long>(type: "bigint", nullable: false),
                    NotificationType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "RECALL"),
                    Title = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Instruction = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    DeliveryStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "PERSISTED")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notification", x => x.NotificationId);
                    table.ForeignKey(
                        name: "FK_Notification_Batch_BatchId",
                        column: x => x.BatchId,
                        principalTable: "Batch",
                        principalColumn: "BatchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Notification_Recall_RecallId",
                        column: x => x.RecallId,
                        principalTable: "Recall",
                        principalColumn: "RecallId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RecallBatch",
                columns: table => new
                {
                    RecallBatchId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecallId = table.Column<long>(type: "bigint", nullable: false),
                    BatchId = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "PENDING"),
                    RecalledQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    UnitId = table.Column<short>(type: "smallint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecallBatch", x => x.RecallBatchId);
                    table.CheckConstraint("CK_RecallBatch_RecalledQuantity", "[RecalledQuantity] IS NULL OR [RecalledQuantity] >= 0");
                    table.CheckConstraint("CK_RecallBatch_Status", "[Status] IN ('PENDING', 'STOPPED', 'RECALLED', 'UNDETERMINED')");
                    table.ForeignKey(
                        name: "FK_RecallBatch_Batch_BatchId",
                        column: x => x.BatchId,
                        principalTable: "Batch",
                        principalColumn: "BatchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecallBatch_Recall_RecallId",
                        column: x => x.RecallId,
                        principalTable: "Recall",
                        principalColumn: "RecallId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecallBatch_UnitOfMeasure_UnitId",
                        column: x => x.UnitId,
                        principalTable: "UnitOfMeasure",
                        principalColumn: "UnitId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RecallOrganizationStatus",
                columns: table => new
                {
                    RecallOrganizationStatusId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecallId = table.Column<long>(type: "bigint", nullable: false),
                    OrganizationId = table.Column<long>(type: "bigint", nullable: false),
                    BatchId = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "PENDING"),
                    StoppedQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    RecalledQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    UndeterminedQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    UnitId = table.Column<short>(type: "smallint", nullable: true),
                    UpdatedBy = table.Column<long>(type: "bigint", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecallOrganizationStatus", x => x.RecallOrganizationStatusId);
                    table.CheckConstraint("CK_RecallOrganizationStatus_Quantities", "([StoppedQuantity] IS NULL OR [StoppedQuantity] >= 0) AND ([RecalledQuantity] IS NULL OR [RecalledQuantity] >= 0) AND ([UndeterminedQuantity] IS NULL OR [UndeterminedQuantity] >= 0)");
                    table.CheckConstraint("CK_RecallOrganizationStatus_Status", "[Status] IN ('PENDING', 'STOPPED', 'RECALLED', 'UNDETERMINED')");
                    table.ForeignKey(
                        name: "FK_RecallOrganizationStatus_Batch_BatchId",
                        column: x => x.BatchId,
                        principalTable: "Batch",
                        principalColumn: "BatchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecallOrganizationStatus_Organization_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organization",
                        principalColumn: "OrganizationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecallOrganizationStatus_Recall_RecallId",
                        column: x => x.RecallId,
                        principalTable: "Recall",
                        principalColumn: "RecallId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecallOrganizationStatus_UnitOfMeasure_UnitId",
                        column: x => x.UnitId,
                        principalTable: "UnitOfMeasure",
                        principalColumn: "UnitId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecallOrganizationStatus_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ShipmentBatch",
                columns: table => new
                {
                    ShipmentBatchId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ShipmentId = table.Column<long>(type: "bigint", nullable: false),
                    BatchId = table.Column<long>(type: "bigint", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitId = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShipmentBatch", x => x.ShipmentBatchId);
                    table.CheckConstraint("CK_ShipmentBatch_Quantity", "[Quantity] >= 0");
                    table.ForeignKey(
                        name: "FK_ShipmentBatch_Batch_BatchId",
                        column: x => x.BatchId,
                        principalTable: "Batch",
                        principalColumn: "BatchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ShipmentBatch_Shipment_ShipmentId",
                        column: x => x.ShipmentId,
                        principalTable: "Shipment",
                        principalColumn: "ShipmentId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ShipmentBatch_UnitOfMeasure_UnitId",
                        column: x => x.UnitId,
                        principalTable: "UnitOfMeasure",
                        principalColumn: "UnitId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TraceabilityEvent",
                columns: table => new
                {
                    EventId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BatchId = table.Column<long>(type: "bigint", nullable: false),
                    EventTypeId = table.Column<short>(type: "smallint", nullable: false),
                    ChainSequence = table.Column<long>(type: "bigint", nullable: false),
                    EventTime = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    RecordedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    ActorId = table.Column<long>(type: "bigint", nullable: false),
                    OrganizationId = table.Column<long>(type: "bigint", nullable: false),
                    LocationText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    EventData = table.Column<string>(type: "nvarchar(max)", nullable: false, defaultValue: "{}"),
                    PreviousHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CurrentHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    HashAlgorithm = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "SHA-256"),
                    SchemaVersion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CanonicalizationVersion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TransformationId = table.Column<long>(type: "bigint", nullable: true),
                    IsPublic = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TraceabilityEvent", x => x.EventId);
                    table.CheckConstraint("CK_TraceabilityEvent_ChainSequence", "[ChainSequence] >= 1");
                    table.ForeignKey(
                        name: "FK_TraceabilityEvent_Batch_BatchId",
                        column: x => x.BatchId,
                        principalTable: "Batch",
                        principalColumn: "BatchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TraceabilityEvent_EventTypeConfig_EventTypeId",
                        column: x => x.EventTypeId,
                        principalTable: "EventTypeConfig",
                        principalColumn: "EventTypeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TraceabilityEvent_Organization_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organization",
                        principalColumn: "OrganizationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TraceabilityEvent_TransformationActivity_TransformationId",
                        column: x => x.TransformationId,
                        principalTable: "TransformationActivity",
                        principalColumn: "TransformationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TraceabilityEvent_UserAccount_ActorId",
                        column: x => x.ActorId,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TransformationInput",
                columns: table => new
                {
                    TransformationInputId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TransformationId = table.Column<long>(type: "bigint", nullable: false),
                    BatchId = table.Column<long>(type: "bigint", nullable: false),
                    UsedQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitId = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransformationInput", x => x.TransformationInputId);
                    table.CheckConstraint("CK_TransformationInput_UsedQuantity", "[UsedQuantity] > 0");
                    table.ForeignKey(
                        name: "FK_TransformationInput_Batch_BatchId",
                        column: x => x.BatchId,
                        principalTable: "Batch",
                        principalColumn: "BatchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransformationInput_TransformationActivity_TransformationId",
                        column: x => x.TransformationId,
                        principalTable: "TransformationActivity",
                        principalColumn: "TransformationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransformationInput_UnitOfMeasure_UnitId",
                        column: x => x.UnitId,
                        principalTable: "UnitOfMeasure",
                        principalColumn: "UnitId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VerificationHistory",
                columns: table => new
                {
                    VerificationId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BatchId = table.Column<long>(type: "bigint", nullable: false),
                    RequestedBy = table.Column<long>(type: "bigint", nullable: true),
                    VerifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ScopeStartSequence = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L),
                    ScopeEndSequence = table.Column<long>(type: "bigint", nullable: false),
                    ComparedCheckpointId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FailureLocation = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    Details = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VerificationHistory", x => x.VerificationId);
                    table.CheckConstraint("CK_VerificationHistory_Scope", "[ScopeEndSequence] >= [ScopeStartSequence]");
                    table.CheckConstraint("CK_VerificationHistory_Status", "[Status] IN ('VALID', 'INVALID', 'UNABLE_TO_VERIFY')");
                    table.ForeignKey(
                        name: "FK_VerificationHistory_Batch_BatchId",
                        column: x => x.BatchId,
                        principalTable: "Batch",
                        principalColumn: "BatchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VerificationHistory_UserAccount_RequestedBy",
                        column: x => x.RequestedBy,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NotificationRecipient",
                columns: table => new
                {
                    NotificationRecipientId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NotificationId = table.Column<long>(type: "bigint", nullable: false),
                    UserId = table.Column<long>(type: "bigint", nullable: true),
                    OrganizationId = table.Column<long>(type: "bigint", nullable: true),
                    ReadAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ProcessedStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "UNREAD"),
                    ProcessedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ProcessedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationRecipient", x => x.NotificationRecipientId);
                    table.CheckConstraint("CK_NotificationRecipient_Recipient", "[UserId] IS NOT NULL OR [OrganizationId] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_NotificationRecipient_Notification_NotificationId",
                        column: x => x.NotificationId,
                        principalTable: "Notification",
                        principalColumn: "NotificationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NotificationRecipient_Organization_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organization",
                        principalColumn: "OrganizationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NotificationRecipient_UserAccount_ProcessedBy",
                        column: x => x.ProcessedBy,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NotificationRecipient_UserAccount_UserId",
                        column: x => x.UserId,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CorrectionRequest",
                columns: table => new
                {
                    CorrectionRequestId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OriginalEventId = table.Column<long>(type: "bigint", nullable: false),
                    PriorCorrectionEventId = table.Column<long>(type: "bigint", nullable: true),
                    RequestedBy = table.Column<long>(type: "bigint", nullable: false),
                    RequestedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    Reason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    OldValuesJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ProposedValuesJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "PENDING"),
                    ReviewedBy = table.Column<long>(type: "bigint", nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    DecisionResult = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    DecisionOperation = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    RejectionReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ApprovalIdempotencyKey = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CorrectionEventId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CorrectionRequest", x => x.CorrectionRequestId);
                    table.CheckConstraint("CK_CorrectionRequest_Status", "[Status] IN ('PENDING', 'APPROVED', 'REJECTED')");
                    table.ForeignKey(
                        name: "FK_CorrectionRequest_TraceabilityEvent_CorrectionEventId",
                        column: x => x.CorrectionEventId,
                        principalTable: "TraceabilityEvent",
                        principalColumn: "EventId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CorrectionRequest_TraceabilityEvent_OriginalEventId",
                        column: x => x.OriginalEventId,
                        principalTable: "TraceabilityEvent",
                        principalColumn: "EventId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CorrectionRequest_TraceabilityEvent_PriorCorrectionEventId",
                        column: x => x.PriorCorrectionEventId,
                        principalTable: "TraceabilityEvent",
                        principalColumn: "EventId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CorrectionRequest_UserAccount_RequestedBy",
                        column: x => x.RequestedBy,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CorrectionRequest_UserAccount_ReviewedBy",
                        column: x => x.ReviewedBy,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LateEventRequest",
                columns: table => new
                {
                    LateEventRequestId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BatchId = table.Column<long>(type: "bigint", nullable: false),
                    EventTypeId = table.Column<short>(type: "smallint", nullable: false),
                    EventTime = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    SubmittedBy = table.Column<long>(type: "bigint", nullable: false),
                    OrganizationId = table.Column<long>(type: "bigint", nullable: false),
                    LocationText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    EventData = table.Column<string>(type: "nvarchar(max)", nullable: false, defaultValue: "{}"),
                    LateReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    ApprovalStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "PENDING"),
                    ReviewedBy = table.Column<long>(type: "bigint", nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    RejectionReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ApprovedEventId = table.Column<long>(type: "bigint", nullable: true),
                    DecisionOperation = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ApprovalIdempotencyKey = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LateEventRequest", x => x.LateEventRequestId);
                    table.CheckConstraint("CK_LateEventRequest_ApprovalStatus", "[ApprovalStatus] IN ('PENDING', 'APPROVED', 'REJECTED')");
                    table.ForeignKey(
                        name: "FK_LateEventRequest_Batch_BatchId",
                        column: x => x.BatchId,
                        principalTable: "Batch",
                        principalColumn: "BatchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LateEventRequest_EventTypeConfig_EventTypeId",
                        column: x => x.EventTypeId,
                        principalTable: "EventTypeConfig",
                        principalColumn: "EventTypeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LateEventRequest_Organization_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organization",
                        principalColumn: "OrganizationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LateEventRequest_TraceabilityEvent_ApprovedEventId",
                        column: x => x.ApprovedEventId,
                        principalTable: "TraceabilityEvent",
                        principalColumn: "EventId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LateEventRequest_UserAccount_ReviewedBy",
                        column: x => x.ReviewedBy,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LateEventRequest_UserAccount_SubmittedBy",
                        column: x => x.SubmittedBy,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "QualityInspection",
                columns: table => new
                {
                    InspectionId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BatchId = table.Column<long>(type: "bigint", nullable: false),
                    EventId = table.Column<long>(type: "bigint", nullable: false),
                    InspectorUserId = table.Column<long>(type: "bigint", nullable: false),
                    InspectionTime = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CriteriaName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    ResultStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ResultDescription = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    EvidenceReference = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QualityInspection", x => x.InspectionId);
                    table.CheckConstraint("CK_QualityInspection_ResultStatus", "[ResultStatus] IN ('PENDING', 'PASSED', 'FAILED', 'PENDING_ACTION')");
                    table.ForeignKey(
                        name: "FK_QualityInspection_Batch_BatchId",
                        column: x => x.BatchId,
                        principalTable: "Batch",
                        principalColumn: "BatchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_QualityInspection_TraceabilityEvent_EventId",
                        column: x => x.EventId,
                        principalTable: "TraceabilityEvent",
                        principalColumn: "EventId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_QualityInspection_UserAccount_InspectorUserId",
                        column: x => x.InspectorUserId,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ShipmentEvent",
                columns: table => new
                {
                    ShipmentEventId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ShipmentId = table.Column<long>(type: "bigint", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EventTime = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    RecordedBy = table.Column<long>(type: "bigint", nullable: false),
                    TemperatureC = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: true),
                    HumidityPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    TraceabilityEventId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShipmentEvent", x => x.ShipmentEventId);
                    table.ForeignKey(
                        name: "FK_ShipmentEvent_Shipment_ShipmentId",
                        column: x => x.ShipmentId,
                        principalTable: "Shipment",
                        principalColumn: "ShipmentId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ShipmentEvent_TraceabilityEvent_TraceabilityEventId",
                        column: x => x.TraceabilityEventId,
                        principalTable: "TraceabilityEvent",
                        principalColumn: "EventId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ShipmentEvent_UserAccount_RecordedBy",
                        column: x => x.RecordedBy,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TransferLine",
                columns: table => new
                {
                    TransferLineId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TransferRequestId = table.Column<long>(type: "bigint", nullable: false),
                    BatchId = table.Column<long>(type: "bigint", nullable: false),
                    TransferredQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitId = table.Column<short>(type: "smallint", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "PENDING"),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    TransferCreatedEventId = table.Column<long>(type: "bigint", nullable: false),
                    TransferConfirmedEventId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransferLine", x => x.TransferLineId);
                    table.UniqueConstraint("AK_TransferLine_TransferLineId_BatchId", x => new { x.TransferLineId, x.BatchId });
                    table.CheckConstraint("CK_TransferLine_Status", "[Status] IN ('PENDING', 'PARTIALLY_CONFIRMED', 'CONFIRMED', 'REJECTED', 'EXPIRED')");
                    table.CheckConstraint("CK_TransferLine_TransferredQuantity", "[TransferredQuantity] > 0");
                    table.ForeignKey(
                        name: "FK_TransferLine_Batch_BatchId",
                        column: x => x.BatchId,
                        principalTable: "Batch",
                        principalColumn: "BatchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferLine_TraceabilityEvent_TransferConfirmedEventId",
                        column: x => x.TransferConfirmedEventId,
                        principalTable: "TraceabilityEvent",
                        principalColumn: "EventId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferLine_TraceabilityEvent_TransferCreatedEventId",
                        column: x => x.TransferCreatedEventId,
                        principalTable: "TraceabilityEvent",
                        principalColumn: "EventId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferLine_TransferRequest_TransferRequestId",
                        column: x => x.TransferRequestId,
                        principalTable: "TransferRequest",
                        principalColumn: "TransferRequestId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferLine_UnitOfMeasure_UnitId",
                        column: x => x.UnitId,
                        principalTable: "UnitOfMeasure",
                        principalColumn: "UnitId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TransformationOutput",
                columns: table => new
                {
                    TransformationOutputId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TransformationId = table.Column<long>(type: "bigint", nullable: false),
                    BatchId = table.Column<long>(type: "bigint", nullable: false),
                    ProducedQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitId = table.Column<short>(type: "smallint", nullable: false),
                    OutputType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "FINISHED_GOOD"),
                    BatchCreatedEventId = table.Column<long>(type: "bigint", nullable: false),
                    ProcessedEventId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransformationOutput", x => x.TransformationOutputId);
                    table.CheckConstraint("CK_TransformationOutput_ProducedQuantity", "[ProducedQuantity] > 0");
                    table.ForeignKey(
                        name: "FK_TransformationOutput_Batch_BatchId",
                        column: x => x.BatchId,
                        principalTable: "Batch",
                        principalColumn: "BatchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransformationOutput_TraceabilityEvent_BatchCreatedEventId",
                        column: x => x.BatchCreatedEventId,
                        principalTable: "TraceabilityEvent",
                        principalColumn: "EventId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransformationOutput_TraceabilityEvent_ProcessedEventId",
                        column: x => x.ProcessedEventId,
                        principalTable: "TraceabilityEvent",
                        principalColumn: "EventId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransformationOutput_TransformationActivity_TransformationId",
                        column: x => x.TransformationId,
                        principalTable: "TransformationActivity",
                        principalColumn: "TransformationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransformationOutput_UnitOfMeasure_UnitId",
                        column: x => x.UnitId,
                        principalTable: "UnitOfMeasure",
                        principalColumn: "UnitId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EventCorrection",
                columns: table => new
                {
                    CorrectionId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OriginalEventId = table.Column<long>(type: "bigint", nullable: false),
                    PriorCorrectionEventId = table.Column<long>(type: "bigint", nullable: true),
                    CorrectionEventId = table.Column<long>(type: "bigint", nullable: false),
                    CorrectionRequestId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventCorrection", x => x.CorrectionId);
                    table.ForeignKey(
                        name: "FK_EventCorrection_CorrectionRequest_CorrectionRequestId",
                        column: x => x.CorrectionRequestId,
                        principalTable: "CorrectionRequest",
                        principalColumn: "CorrectionRequestId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EventCorrection_TraceabilityEvent_CorrectionEventId",
                        column: x => x.CorrectionEventId,
                        principalTable: "TraceabilityEvent",
                        principalColumn: "EventId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EventCorrection_TraceabilityEvent_OriginalEventId",
                        column: x => x.OriginalEventId,
                        principalTable: "TraceabilityEvent",
                        principalColumn: "EventId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EventCorrection_TraceabilityEvent_PriorCorrectionEventId",
                        column: x => x.PriorCorrectionEventId,
                        principalTable: "TraceabilityEvent",
                        principalColumn: "EventId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TransferReservation",
                columns: table => new
                {
                    TransferReservationId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TransferLineId = table.Column<long>(type: "bigint", nullable: false),
                    BatchId = table.Column<long>(type: "bigint", nullable: false),
                    SenderOrganizationId = table.Column<long>(type: "bigint", nullable: false),
                    ReservedQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    RemainingReservedQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "ACTIVE"),
                    FinalizedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    FinalizationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UpdatedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransferReservation", x => x.TransferReservationId);
                    table.UniqueConstraint("AK_TransferReservation_TransferReservationId_TransferLineId_BatchId", x => new { x.TransferReservationId, x.TransferLineId, x.BatchId });
                    table.CheckConstraint("CK_TransferReservation_Expiry", "[ExpiresAt] > [CreatedAt]");
                    table.CheckConstraint("CK_TransferReservation_Quantities", "[ReservedQuantity] > 0 AND [RemainingReservedQuantity] >= 0 AND [RemainingReservedQuantity] <= [ReservedQuantity]");
                    table.CheckConstraint("CK_TransferReservation_Status", "[Status] IN ('ACTIVE', 'SETTLED', 'EXPIRED', 'RELEASED')");
                    table.ForeignKey(
                        name: "FK_TransferReservation_Batch_BatchId",
                        column: x => x.BatchId,
                        principalTable: "Batch",
                        principalColumn: "BatchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferReservation_Organization_SenderOrganizationId",
                        column: x => x.SenderOrganizationId,
                        principalTable: "Organization",
                        principalColumn: "OrganizationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferReservation_TransferLine_TransferLineId",
                        column: x => x.TransferLineId,
                        principalTable: "TransferLine",
                        principalColumn: "TransferLineId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferReservation_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TransformationAllocation",
                columns: table => new
                {
                    AllocationId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TransformationInputId = table.Column<long>(type: "bigint", nullable: false),
                    TransformationOutputId = table.Column<long>(type: "bigint", nullable: false),
                    AllocatedQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitId = table.Column<short>(type: "smallint", nullable: false),
                    AllocationMethod = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransformationAllocation", x => x.AllocationId);
                    table.CheckConstraint("CK_TransformationAllocation_AllocatedQuantity", "[AllocatedQuantity] >= 0");
                    table.ForeignKey(
                        name: "FK_TransformationAllocation_TransformationInput_TransformationInputId",
                        column: x => x.TransformationInputId,
                        principalTable: "TransformationInput",
                        principalColumn: "TransformationInputId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransformationAllocation_TransformationOutput_TransformationOutputId",
                        column: x => x.TransformationOutputId,
                        principalTable: "TransformationOutput",
                        principalColumn: "TransformationOutputId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransformationAllocation_UnitOfMeasure_UnitId",
                        column: x => x.UnitId,
                        principalTable: "UnitOfMeasure",
                        principalColumn: "UnitId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TransferReceipt",
                columns: table => new
                {
                    TransferReceiptId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TransferLineId = table.Column<long>(type: "bigint", nullable: false),
                    TransferReservationId = table.Column<long>(type: "bigint", nullable: false),
                    BatchId = table.Column<long>(type: "bigint", nullable: false),
                    AcceptedQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false, defaultValue: 0m),
                    RejectedQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false, defaultValue: 0m),
                    UnitId = table.Column<short>(type: "smallint", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RecordedBy = table.Column<long>(type: "bigint", nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    EventId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransferReceipt", x => x.TransferReceiptId);
                    table.CheckConstraint("CK_TransferReceipt_Quantities", "[AcceptedQuantity] >= 0 AND [RejectedQuantity] >= 0 AND ([AcceptedQuantity] + [RejectedQuantity]) > 0");
                    table.ForeignKey(
                        name: "FK_TransferReceipt_Batch_BatchId",
                        column: x => x.BatchId,
                        principalTable: "Batch",
                        principalColumn: "BatchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferReceipt_TraceabilityEvent_EventId",
                        column: x => x.EventId,
                        principalTable: "TraceabilityEvent",
                        principalColumn: "EventId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferReceipt_TransferLine_TransferLineId_BatchId",
                        columns: x => new { x.TransferLineId, x.BatchId },
                        principalTable: "TransferLine",
                        principalColumns: new[] { "TransferLineId", "BatchId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferReceipt_TransferReservation_TransferReservationId_TransferLineId_BatchId",
                        columns: x => new { x.TransferReservationId, x.TransferLineId, x.BatchId },
                        principalTable: "TransferReservation",
                        principalColumns: new[] { "TransferReservationId", "TransferLineId", "BatchId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferReceipt_UnitOfMeasure_UnitId",
                        column: x => x.UnitId,
                        principalTable: "UnitOfMeasure",
                        principalColumn: "UnitId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferReceipt_UserAccount_RecordedBy",
                        column: x => x.RecordedBy,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLog_ActionCode",
                table: "AuditLog",
                column: "ActionCode");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLog_ActionTime",
                table: "AuditLog",
                column: "ActionTime");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLog_OrganizationId",
                table: "AuditLog",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLog_UserId",
                table: "AuditLog",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Batch_BatchCode",
                table: "Batch",
                column: "BatchCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Batch_CreatedAt",
                table: "Batch",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Batch_CreatedBy",
                table: "Batch",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Batch_FarmId",
                table: "Batch",
                column: "FarmId");

            migrationBuilder.CreateIndex(
                name: "IX_Batch_OrganizationId_LifecycleStatus",
                table: "Batch",
                columns: new[] { "OrganizationId", "LifecycleStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_Batch_ProductId_LifecycleStatus",
                table: "Batch",
                columns: new[] { "ProductId", "LifecycleStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_Batch_UnitId",
                table: "Batch",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_Batch_VerificationStatus",
                table: "Batch",
                column: "VerificationStatus");

            migrationBuilder.CreateIndex(
                name: "IX_BatchCustodyBalance_BatchId_OrganizationId",
                table: "BatchCustodyBalance",
                columns: new[] { "BatchId", "OrganizationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BatchCustodyBalance_OrganizationId",
                table: "BatchCustodyBalance",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_BatchCustodyBalance_UnitId",
                table: "BatchCustodyBalance",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_BatchPublicField_ApprovedBy",
                table: "BatchPublicField",
                column: "ApprovedBy");

            migrationBuilder.CreateIndex(
                name: "IX_BatchPublicField_BatchId_PublicDataConfigId",
                table: "BatchPublicField",
                columns: new[] { "BatchId", "PublicDataConfigId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BatchPublicField_PublicDataConfigId",
                table: "BatchPublicField",
                column: "PublicDataConfigId");

            migrationBuilder.CreateIndex(
                name: "IX_BatchQR_BatchId",
                table: "BatchQR",
                column: "BatchId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BatchQR_PublicPath",
                table: "BatchQR",
                column: "PublicPath",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BatchQR_QRCodeValue",
                table: "BatchQR",
                column: "QRCodeValue",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CheckpointMirror_BatchId_ChainSequence_CheckpointHash",
                table: "CheckpointMirror",
                columns: new[] { "BatchId", "ChainSequence", "CheckpointHash" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CheckpointMirror_CreatedBy",
                table: "CheckpointMirror",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_CorrectionRequest_CorrectionEventId",
                table: "CorrectionRequest",
                column: "CorrectionEventId",
                unique: true,
                filter: "[CorrectionEventId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CorrectionRequest_OriginalEventId",
                table: "CorrectionRequest",
                column: "OriginalEventId");

            migrationBuilder.CreateIndex(
                name: "IX_CorrectionRequest_PriorCorrectionEventId",
                table: "CorrectionRequest",
                column: "PriorCorrectionEventId");

            migrationBuilder.CreateIndex(
                name: "IX_CorrectionRequest_RequestedBy",
                table: "CorrectionRequest",
                column: "RequestedBy");

            migrationBuilder.CreateIndex(
                name: "IX_CorrectionRequest_ReviewedBy",
                table: "CorrectionRequest",
                column: "ReviewedBy");

            migrationBuilder.CreateIndex(
                name: "IX_EventCorrection_CorrectionEventId",
                table: "EventCorrection",
                column: "CorrectionEventId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EventCorrection_CorrectionRequestId",
                table: "EventCorrection",
                column: "CorrectionRequestId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EventCorrection_OriginalEventId",
                table: "EventCorrection",
                column: "OriginalEventId");

            migrationBuilder.CreateIndex(
                name: "IX_EventCorrection_PriorCorrectionEventId",
                table: "EventCorrection",
                column: "PriorCorrectionEventId");

            migrationBuilder.CreateIndex(
                name: "IX_EventTypeConfig_EventTypeCode",
                table: "EventTypeConfig",
                column: "EventTypeCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Farm_AreaUnitId",
                table: "Farm",
                column: "AreaUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_Farm_FarmCode",
                table: "Farm",
                column: "FarmCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Farm_OrganizationId",
                table: "Farm",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_LateEventRequest_ApprovedEventId",
                table: "LateEventRequest",
                column: "ApprovedEventId",
                unique: true,
                filter: "[ApprovedEventId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LateEventRequest_BatchId",
                table: "LateEventRequest",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_LateEventRequest_EventTypeId",
                table: "LateEventRequest",
                column: "EventTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_LateEventRequest_OrganizationId",
                table: "LateEventRequest",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_LateEventRequest_ReviewedBy",
                table: "LateEventRequest",
                column: "ReviewedBy");

            migrationBuilder.CreateIndex(
                name: "IX_LateEventRequest_SubmittedBy",
                table: "LateEventRequest",
                column: "SubmittedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Notification_BatchId",
                table: "Notification",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_Notification_CreatedAt",
                table: "Notification",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Notification_RecallId",
                table: "Notification",
                column: "RecallId");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationRecipient_NotificationId_UserId_OrganizationId",
                table: "NotificationRecipient",
                columns: new[] { "NotificationId", "UserId", "OrganizationId" },
                unique: true,
                filter: "[UserId] IS NOT NULL AND [OrganizationId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationRecipient_OrganizationId",
                table: "NotificationRecipient",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationRecipient_ProcessedBy",
                table: "NotificationRecipient",
                column: "ProcessedBy");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationRecipient_UserId",
                table: "NotificationRecipient",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Organization_OrganizationCode",
                table: "Organization",
                column: "OrganizationCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Organization_OrganizationName",
                table: "Organization",
                column: "OrganizationName");

            migrationBuilder.CreateIndex(
                name: "IX_Organization_Status",
                table: "Organization",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationMember_OrganizationId_UserId",
                table: "OrganizationMember",
                columns: new[] { "OrganizationId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationMember_UserId",
                table: "OrganizationMember",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Permission_PermissionCode",
                table: "Permission",
                column: "PermissionCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Product_CategoryId",
                table: "Product",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Product_ProductCode",
                table: "Product",
                column: "ProductCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Product_UnitId",
                table: "Product",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductCategory_CategoryCode",
                table: "ProductCategory",
                column: "CategoryCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductCategory_DefaultUnitId",
                table: "ProductCategory",
                column: "DefaultUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_PublicDataConfig_FieldKey",
                table: "PublicDataConfig",
                column: "FieldKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QualityInspection_BatchId",
                table: "QualityInspection",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_QualityInspection_EventId",
                table: "QualityInspection",
                column: "EventId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QualityInspection_InspectorUserId",
                table: "QualityInspection",
                column: "InspectorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Recall_ApprovedBy",
                table: "Recall",
                column: "ApprovedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Recall_CreatedBy",
                table: "Recall",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Recall_RecallScopeId",
                table: "Recall",
                column: "RecallScopeId");

            migrationBuilder.CreateIndex(
                name: "IX_RecallBatch_BatchId",
                table: "RecallBatch",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_RecallBatch_RecallId_BatchId",
                table: "RecallBatch",
                columns: new[] { "RecallId", "BatchId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RecallBatch_UnitId",
                table: "RecallBatch",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_RecallOrganizationStatus_BatchId",
                table: "RecallOrganizationStatus",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_RecallOrganizationStatus_OrganizationId",
                table: "RecallOrganizationStatus",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_RecallOrganizationStatus_RecallId_OrganizationId_BatchId",
                table: "RecallOrganizationStatus",
                columns: new[] { "RecallId", "OrganizationId", "BatchId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RecallOrganizationStatus_UnitId",
                table: "RecallOrganizationStatus",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_RecallOrganizationStatus_UpdatedBy",
                table: "RecallOrganizationStatus",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_RecallScope_ScopeName",
                table: "RecallScope",
                column: "ScopeName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RecoveryOperation_InitiatedBy",
                table: "RecoveryOperation",
                column: "InitiatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshToken_ExpiresAt",
                table: "RefreshToken",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshToken_ReplacedByTokenId",
                table: "RefreshToken",
                column: "ReplacedByTokenId");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshToken_TokenHash",
                table: "RefreshToken",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RefreshToken_UserId",
                table: "RefreshToken",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Role_IsActive",
                table: "Role",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_Role_RoleName",
                table: "Role",
                column: "RoleName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RolePermission_PermissionId",
                table: "RolePermission",
                column: "PermissionId");

            migrationBuilder.CreateIndex(
                name: "IX_Shipment_CarrierOrganizationId",
                table: "Shipment",
                column: "CarrierOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_Shipment_CreatedBy",
                table: "Shipment",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Shipment_ShipmentCode",
                table: "Shipment",
                column: "ShipmentCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShipmentBatch_BatchId",
                table: "ShipmentBatch",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_ShipmentBatch_ShipmentId_BatchId",
                table: "ShipmentBatch",
                columns: new[] { "ShipmentId", "BatchId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShipmentBatch_UnitId",
                table: "ShipmentBatch",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_ShipmentEvent_RecordedBy",
                table: "ShipmentEvent",
                column: "RecordedBy");

            migrationBuilder.CreateIndex(
                name: "IX_ShipmentEvent_ShipmentId",
                table: "ShipmentEvent",
                column: "ShipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_ShipmentEvent_TraceabilityEventId",
                table: "ShipmentEvent",
                column: "TraceabilityEventId",
                unique: true,
                filter: "[TraceabilityEventId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TraceabilityEvent_ActorId",
                table: "TraceabilityEvent",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_TraceabilityEvent_BatchId_ChainSequence",
                table: "TraceabilityEvent",
                columns: new[] { "BatchId", "ChainSequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TraceabilityEvent_EventTime",
                table: "TraceabilityEvent",
                column: "EventTime");

            migrationBuilder.CreateIndex(
                name: "IX_TraceabilityEvent_EventTypeId",
                table: "TraceabilityEvent",
                column: "EventTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_TraceabilityEvent_OrganizationId",
                table: "TraceabilityEvent",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_TraceabilityEvent_RecordedAt",
                table: "TraceabilityEvent",
                column: "RecordedAt");

            migrationBuilder.CreateIndex(
                name: "IX_TraceabilityEvent_TransformationId",
                table: "TraceabilityEvent",
                column: "TransformationId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferLine_BatchId",
                table: "TransferLine",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferLine_TransferConfirmedEventId",
                table: "TransferLine",
                column: "TransferConfirmedEventId",
                unique: true,
                filter: "[TransferConfirmedEventId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TransferLine_TransferCreatedEventId",
                table: "TransferLine",
                column: "TransferCreatedEventId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TransferLine_TransferRequestId_BatchId",
                table: "TransferLine",
                columns: new[] { "TransferRequestId", "BatchId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TransferLine_UnitId",
                table: "TransferLine",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferReceipt_BatchId",
                table: "TransferReceipt",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferReceipt_EventId",
                table: "TransferReceipt",
                column: "EventId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TransferReceipt_RecordedBy",
                table: "TransferReceipt",
                column: "RecordedBy");

            migrationBuilder.CreateIndex(
                name: "IX_TransferReceipt_TransferLineId_BatchId",
                table: "TransferReceipt",
                columns: new[] { "TransferLineId", "BatchId" });

            migrationBuilder.CreateIndex(
                name: "IX_TransferReceipt_TransferReservationId_TransferLineId_BatchId",
                table: "TransferReceipt",
                columns: new[] { "TransferReservationId", "TransferLineId", "BatchId" });

            migrationBuilder.CreateIndex(
                name: "IX_TransferReceipt_UnitId",
                table: "TransferReceipt",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferRequest_CreatedBy",
                table: "TransferRequest",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_TransferRequest_ReceiverOrganizationId",
                table: "TransferRequest",
                column: "ReceiverOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferRequest_SenderOrganizationId",
                table: "TransferRequest",
                column: "SenderOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferReservation_BatchId",
                table: "TransferReservation",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferReservation_SenderOrganizationId",
                table: "TransferReservation",
                column: "SenderOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferReservation_TransferLineId",
                table: "TransferReservation",
                column: "TransferLineId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferReservation_UpdatedBy",
                table: "TransferReservation",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_TransformationActivity_OrganizationId",
                table: "TransformationActivity",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_TransformationActivity_UnitId",
                table: "TransformationActivity",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_TransformationAllocation_TransformationInputId_TransformationOutputId",
                table: "TransformationAllocation",
                columns: new[] { "TransformationInputId", "TransformationOutputId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TransformationAllocation_TransformationOutputId",
                table: "TransformationAllocation",
                column: "TransformationOutputId");

            migrationBuilder.CreateIndex(
                name: "IX_TransformationAllocation_UnitId",
                table: "TransformationAllocation",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_TransformationInput_BatchId",
                table: "TransformationInput",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_TransformationInput_TransformationId_BatchId",
                table: "TransformationInput",
                columns: new[] { "TransformationId", "BatchId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TransformationInput_UnitId",
                table: "TransformationInput",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_TransformationOutput_BatchCreatedEventId",
                table: "TransformationOutput",
                column: "BatchCreatedEventId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TransformationOutput_BatchId",
                table: "TransformationOutput",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_TransformationOutput_ProcessedEventId",
                table: "TransformationOutput",
                column: "ProcessedEventId",
                unique: true,
                filter: "[ProcessedEventId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TransformationOutput_TransformationId_BatchId",
                table: "TransformationOutput",
                columns: new[] { "TransformationId", "BatchId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TransformationOutput_UnitId",
                table: "TransformationOutput",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_UnitOfMeasure_UnitCode",
                table: "UnitOfMeasure",
                column: "UnitCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserAccount_Email",
                table: "UserAccount",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserAccount_Status",
                table: "UserAccount",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_UserAccount_Username",
                table: "UserAccount",
                column: "Username",
                unique: true,
                filter: "[Username] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_UserOrganizationRole_GrantedBy",
                table: "UserOrganizationRole",
                column: "GrantedBy");

            migrationBuilder.CreateIndex(
                name: "IX_UserOrganizationRole_OrganizationId_UserId_RoleId",
                table: "UserOrganizationRole",
                columns: new[] { "OrganizationId", "UserId", "RoleId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserOrganizationRole_RoleId",
                table: "UserOrganizationRole",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_UserOrganizationRole_UserId",
                table: "UserOrganizationRole",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_VerificationHistory_BatchId",
                table: "VerificationHistory",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_VerificationHistory_RequestedBy",
                table: "VerificationHistory",
                column: "RequestedBy");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuditLog");

            migrationBuilder.DropTable(
                name: "BatchCustodyBalance");

            migrationBuilder.DropTable(
                name: "BatchPublicField");

            migrationBuilder.DropTable(
                name: "BatchQR");

            migrationBuilder.DropTable(
                name: "CheckpointMirror");

            migrationBuilder.DropTable(
                name: "EventCorrection");

            migrationBuilder.DropTable(
                name: "LateEventRequest");

            migrationBuilder.DropTable(
                name: "NotificationRecipient");

            migrationBuilder.DropTable(
                name: "OrganizationMember");

            migrationBuilder.DropTable(
                name: "QualityInspection");

            migrationBuilder.DropTable(
                name: "RecallBatch");

            migrationBuilder.DropTable(
                name: "RecallOrganizationStatus");

            migrationBuilder.DropTable(
                name: "RecoveryOperation");

            migrationBuilder.DropTable(
                name: "RefreshToken");

            migrationBuilder.DropTable(
                name: "RolePermission");

            migrationBuilder.DropTable(
                name: "ShipmentBatch");

            migrationBuilder.DropTable(
                name: "ShipmentEvent");

            migrationBuilder.DropTable(
                name: "TransferReceipt");

            migrationBuilder.DropTable(
                name: "TransformationAllocation");

            migrationBuilder.DropTable(
                name: "UserOrganizationRole");

            migrationBuilder.DropTable(
                name: "VerificationHistory");

            migrationBuilder.DropTable(
                name: "PublicDataConfig");

            migrationBuilder.DropTable(
                name: "CorrectionRequest");

            migrationBuilder.DropTable(
                name: "Notification");

            migrationBuilder.DropTable(
                name: "Permission");

            migrationBuilder.DropTable(
                name: "Shipment");

            migrationBuilder.DropTable(
                name: "TransferReservation");

            migrationBuilder.DropTable(
                name: "TransformationInput");

            migrationBuilder.DropTable(
                name: "TransformationOutput");

            migrationBuilder.DropTable(
                name: "Role");

            migrationBuilder.DropTable(
                name: "Recall");

            migrationBuilder.DropTable(
                name: "TransferLine");

            migrationBuilder.DropTable(
                name: "RecallScope");

            migrationBuilder.DropTable(
                name: "TraceabilityEvent");

            migrationBuilder.DropTable(
                name: "TransferRequest");

            migrationBuilder.DropTable(
                name: "Batch");

            migrationBuilder.DropTable(
                name: "EventTypeConfig");

            migrationBuilder.DropTable(
                name: "TransformationActivity");

            migrationBuilder.DropTable(
                name: "Farm");

            migrationBuilder.DropTable(
                name: "Product");

            migrationBuilder.DropTable(
                name: "UserAccount");

            migrationBuilder.DropTable(
                name: "Organization");

            migrationBuilder.DropTable(
                name: "ProductCategory");

            migrationBuilder.DropTable(
                name: "UnitOfMeasure");
        }
    }
}
