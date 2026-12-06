using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using AgriTraceability.Infrastructure.Persistence.Context;

#nullable disable

namespace AgriTraceability.Infrastructure.Persistence.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261205160000_ProvisionStage4EventPermission")]
    public partial class ProvisionStage4EventPermission : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                IF NOT EXISTS (
                    SELECT 1 FROM [Permission]
                    WHERE [PermissionCode] = 'batch.event.create')
                BEGIN
                    INSERT INTO [Permission]
                        ([PermissionCode], [PermissionName], [Description])
                    VALUES
                        ('batch.event.create',
                         'Create supply-chain events',
                         'Allows creation of approved supply-chain events within the matching Organization scope.');
                END
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DELETE FROM [Permission]
                WHERE [PermissionCode] = 'batch.event.create';
                """);
        }
    }
}
