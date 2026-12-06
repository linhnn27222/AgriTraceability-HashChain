using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using AgriTraceability.Infrastructure.Persistence.Context;

#nullable disable

namespace AgriTraceability.Infrastructure.Persistence.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261206060000_EnableStage4Transported")]
    public partial class EnableStage4Transported : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                MERGE [dbo].[EventTypeConfig] AS target
                USING (VALUES ('TRANSPORTED', 'Shipment-linked transported event', '1.0', 1))
                    AS source ([EventTypeCode], [EventName], [DefaultSchemaVersion], [IsActive])
                ON target.[EventTypeCode] = source.[EventTypeCode]
                WHEN MATCHED THEN UPDATE SET
                    target.[EventName] = source.[EventName],
                    target.[DefaultSchemaVersion] = source.[DefaultSchemaVersion],
                    target.[IsActive] = source.[IsActive]
                WHEN NOT MATCHED THEN INSERT
                    ([EventTypeCode], [EventName], [DefaultSchemaVersion], [IsActive])
                    VALUES (source.[EventTypeCode], source.[EventName], source.[DefaultSchemaVersion], source.[IsActive]);
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "DELETE FROM [dbo].[EventTypeConfig] WHERE [EventTypeCode] = 'TRANSPORTED';");
        }
    }
}
