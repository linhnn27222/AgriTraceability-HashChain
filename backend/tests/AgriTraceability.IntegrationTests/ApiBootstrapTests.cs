using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Security.Cryptography;

namespace AgriTraceability.IntegrationTests;

[Collection(SqlServerTestCollection.Name)]
public sealed class ApiBootstrapTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ApiBootstrapTests(WebApplicationFactory<Program> factory)
    {
        var connectionString = Environment.GetEnvironmentVariable("AGRI_TEST_SQLSERVER_CONNECTION")
            ?? throw new InvalidOperationException(
                "AGRI_TEST_SQLSERVER_CONNECTION must be configured for this test.");
        var testSecretKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

        _client = factory
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.UseSetting(
                    "ConnectionStrings:SqlServer",
                    connectionString);
                builder.UseSetting("Jwt:Issuer", "AgriTraceability.Test");
                builder.UseSetting("Jwt:Audience", "AgriTraceability.TestClient");
                builder.UseSetting("Jwt:SecretKey", testSecretKey);
            })
            .CreateClient();
    }

    [SqlServerFact]
    public async Task Health_endpoint_returns_healthy()
    {
        using var response = await _client.GetAsync("/health");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", body);
    }

    [SqlServerFact]
    public async Task Swagger_document_is_available_in_development()
    {
        using var response = await _client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("openapi", await response.Content.ReadAsStringAsync());
    }
}
