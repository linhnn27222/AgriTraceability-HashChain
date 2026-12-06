using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace AgriTraceability.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SeedSystemRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Role",
                columns: new[] { "RoleId", "Description", "IsActive", "IsSystemRole", "RoleName" },
                values: new object[,]
                {
                    { (short)1, "Manages accounts and system data within the assigned organization.", true, true, "Administrator" },
                    { (short)2, "Manages production activities within the assigned organization.", true, true, "Producer" },
                    { (short)3, "Manages processing activities within the assigned organization.", true, true, "Processor" },
                    { (short)4, "Manages distribution activities within the assigned organization.", true, true, "Distributor" },
                    { (short)5, "Manages retail activities within the assigned organization.", true, true, "Retailer" },
                    { (short)6, "Can access public traceability information without signing in.", true, true, "Consumer" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Role",
                keyColumn: "RoleId",
                keyValue: (short)1);

            migrationBuilder.DeleteData(
                table: "Role",
                keyColumn: "RoleId",
                keyValue: (short)2);

            migrationBuilder.DeleteData(
                table: "Role",
                keyColumn: "RoleId",
                keyValue: (short)3);

            migrationBuilder.DeleteData(
                table: "Role",
                keyColumn: "RoleId",
                keyValue: (short)4);

            migrationBuilder.DeleteData(
                table: "Role",
                keyColumn: "RoleId",
                keyValue: (short)5);

            migrationBuilder.DeleteData(
                table: "Role",
                keyColumn: "RoleId",
                keyValue: (short)6);
        }
    }
}
