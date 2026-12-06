using AgriTraceability.Infrastructure.Persistence.Context;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using AgriTraceability.Domain.Entities;

namespace AgriTraceability.IntegrationTests;

[Collection(SqlServerTestCollection.Name)]
public sealed class SqlServerConnectionTests
{
    [SqlServerFact]
    public async Task Test_database_supports_migrations_and_basic_crud()
    {
        var connectionString = Environment.GetEnvironmentVariable("AGRI_TEST_SQLSERVER_CONNECTION");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "AGRI_TEST_SQLSERVER_CONNECTION must be configured for this test.");
        }

        var connection = new SqlConnectionStringBuilder(connectionString);
        if (!connection.InitialCatalog.EndsWith("_Test", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "SQL integration tests require a dedicated database whose name ends in _Test.");
        }

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        await using var context = new ApplicationDbContext(options);

        Assert.True(await context.Database.CanConnectAsync());
        await context.Database.MigrateAsync();

        await using var transaction = await context.Database.BeginTransactionAsync();
        var organization = new Organization
        {
            OrganizationCode = $"IT-{Guid.NewGuid():N}",
            OrganizationName = "Integration Test Organization",
            OrganizationType = "TEST",
            Status = "ACTIVE"
        };
        context.Organizations.Add(organization);
        await context.SaveChangesAsync();

        var persisted = await context.Organizations
            .SingleAsync(entity => entity.OrganizationId == organization.OrganizationId);
        Assert.Equal(organization.OrganizationCode, persisted.OrganizationCode);

        persisted.Status = "INACTIVE";
        await context.SaveChangesAsync();
        Assert.Equal(
            "INACTIVE",
            await context.Organizations
                .Where(entity => entity.OrganizationId == organization.OrganizationId)
                .Select(entity => entity.Status)
                .SingleAsync());

        await transaction.RollbackAsync();
    }
}

public sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        var connectionString = Environment.GetEnvironmentVariable(
            "AGRI_TEST_SQLSERVER_CONNECTION");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Skip = "Set AGRI_TEST_SQLSERVER_CONNECTION to a dedicated database ending in _Test.";
            return;
        }

        var connection = new SqlConnectionStringBuilder(connectionString);
        if (!connection.InitialCatalog.EndsWith(
                "_Test",
                StringComparison.OrdinalIgnoreCase))
        {
            Skip = "SQL Server integration tests require a dedicated database ending in _Test.";
        }
    }
}
