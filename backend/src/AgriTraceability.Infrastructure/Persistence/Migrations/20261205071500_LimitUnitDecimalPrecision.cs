using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgriTraceability.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LimitUnitDecimalPrecision : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                IF EXISTS (
                    SELECT 1
                    FROM [dbo].[UnitOfMeasure]
                    WHERE [DecimalPrecision] > 3
                )
                BEGIN
                    THROW 51000, 'Migration blocked: UnitOfMeasure.DecimalPrecision contains values greater than 3. Remediation is required; no data was changed.', 1;
                END;
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE [dbo].[UnitOfMeasure]
                    DROP CONSTRAINT [CK_UnitOfMeasure_DecimalPrecision];

                ALTER TABLE [dbo].[UnitOfMeasure]
                    ADD CONSTRAINT [CK_UnitOfMeasure_DecimalPrecision]
                    CHECK ([DecimalPrecision] BETWEEN 0 AND 3);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                ALTER TABLE [dbo].[UnitOfMeasure]
                    DROP CONSTRAINT [CK_UnitOfMeasure_DecimalPrecision];

                ALTER TABLE [dbo].[UnitOfMeasure]
                    ADD CONSTRAINT [CK_UnitOfMeasure_DecimalPrecision]
                    CHECK ([DecimalPrecision] BETWEEN 0 AND 6);
                """);
        }
    }
}
