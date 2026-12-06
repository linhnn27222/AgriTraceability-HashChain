using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgriTraceability.Infrastructure.Persistence.Migrations
{
    public partial class AddIdempotencyRecord : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "IdempotencyRecord",
                columns: table => new
                {
                    IdempotencyRecordId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ActorId = table.Column<long>(type: "bigint", nullable: false),
                    OrganizationId = table.Column<long>(type: "bigint", nullable: false),
                    OperationScope = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IdempotencyKey = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    RequestFingerprint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "IN_PROGRESS"),
                    ResponseStatusCode = table.Column<short>(type: "smallint", nullable: true),
                    ResponseBody = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<System.DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    FinalizedAt = table.Column<System.DateTime?>(type: "datetime2(3)", nullable: true),
                    ExpiresAt = table.Column<System.DateTime?>(type: "datetime2(3)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IdempotencyRecord", x => x.IdempotencyRecordId);
                    table.CheckConstraint(
                        "CK_IdempotencyRecord_Status",
                        "[Status] IN ('IN_PROGRESS', 'COMPLETED', 'FAILED')");
                    table.ForeignKey(
                        name: "FK_IdempotencyRecord_UserAccount_ActorId",
                        column: x => x.ActorId,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IdempotencyRecord_Organization_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organization",
                        principalColumn: "OrganizationId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IdempotencyRecord_ActorId_OrganizationId_OperationScope_IdempotencyKey",
                table: "IdempotencyRecord",
                columns: new[] { "ActorId", "OrganizationId", "OperationScope", "IdempotencyKey" },
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "IdempotencyRecord");
        }
    }
}
