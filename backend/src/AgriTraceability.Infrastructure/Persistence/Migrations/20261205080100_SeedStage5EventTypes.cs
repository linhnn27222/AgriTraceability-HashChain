using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgriTraceability.Infrastructure.Persistence.Migrations
{
    public partial class SeedStage5EventTypes : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                MERGE [dbo].[EventTypeConfig] AS target
                USING (VALUES
                    ('BATCH_CREATED', 'Batch created', '1.0', 1),
                    ('TRANSFER_CREATED', 'Transfer created', '1.0', 1),
                    ('RECEIVED', 'Transfer receipt received', '1.0', 1),
                    ('TRANSFER_CONFIRMED', 'Transfer confirmed', '1.0', 1),
                    ('PROCESSED', 'Transformation processed', '1.0', 1),
                    ('QUALITY_CHECKED', 'Quality checked', '1.0', 1)
                ) AS source ([EventTypeCode], [EventName], [DefaultSchemaVersion], [IsActive])
                ON target.[EventTypeCode] = source.[EventTypeCode]
                WHEN MATCHED THEN
                    UPDATE SET
                        target.[EventName] = source.[EventName],
                        target.[DefaultSchemaVersion] = source.[DefaultSchemaVersion],
                        target.[IsActive] = source.[IsActive]
                WHEN NOT MATCHED THEN
                    INSERT ([EventTypeCode], [EventName], [DefaultSchemaVersion], [IsActive])
                    VALUES (source.[EventTypeCode], source.[EventName], source.[DefaultSchemaVersion], source.[IsActive]);
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DELETE FROM [dbo].[EventTypeConfig]
                WHERE [EventTypeCode] IN (
                    'BATCH_CREATED',
                    'TRANSFER_CREATED',
                    'RECEIVED',
                    'TRANSFER_CONFIRMED',
                    'PROCESSED',
                    'QUALITY_CHECKED'
                );
                """);
        }
    }
}
