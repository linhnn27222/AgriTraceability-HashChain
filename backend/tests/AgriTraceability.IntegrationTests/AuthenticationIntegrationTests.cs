using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Claims;
using AgriTraceability.API.Authorization;
using AgriTraceability.Application.DTOs;
using AgriTraceability.Application.Interfaces;
using AgriTraceability.Domain.Entities;
using AgriTraceability.Infrastructure.Persistence.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AgriTraceability.IntegrationTests;

[Collection(SqlServerTestCollection.Name)]
public sealed class AuthenticationIntegrationTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private const string TestPassword = "Test-Password-123!";
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public AuthenticationIntegrationTests(WebApplicationFactory<Program> factory)
    {
        var connectionString = Environment.GetEnvironmentVariable("AGRI_TEST_SQLSERVER_CONNECTION")
            ?? throw new InvalidOperationException(
                "AGRI_TEST_SQLSERVER_CONNECTION must be configured for this test.");
        var secretBytes = new byte[32];
        using (var random = RandomNumberGenerator.Create())
        {
            random.GetBytes(secretBytes);
        }

        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:SqlServer", connectionString);
            builder.UseSetting("Jwt:Issuer", "AgriTraceability.IntegrationTests");
            builder.UseSetting("Jwt:Audience", "AgriTraceability.IntegrationTests");
            builder.UseSetting("Jwt:SecretKey", Convert.ToBase64String(secretBytes));
        });
        _client = _factory.CreateClient();
    }

    [SqlServerFact]
    public async Task Login_refresh_rotation_and_logout_revoke_the_session()
    {
        var seeded = await CreateUserAsync("Producer");

        using var invalidLogin = await _client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { login = seeded.Email, password = "incorrect-password" });
        Assert.Equal(HttpStatusCode.Unauthorized, invalidLogin.StatusCode);

        var loginResponse = await _client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { login = seeded.Email, password = TestPassword });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResult>();
        Assert.NotNull(login);
        Assert.Contains("Producer", login.User.Roles);
        Assert.InRange(
            (login.ExpiresAt - DateTime.UtcNow).TotalMinutes,
            14,
            15.1);

        var responseBody = await loginResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain(TestPassword, responseBody, StringComparison.Ordinal);
        Assert.DoesNotContain(seeded.PasswordHash, responseBody, StringComparison.Ordinal);

        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var storedHash = await context.RefreshTokens
                .Where(token => token.UserId == seeded.UserId)
                .Select(token => token.TokenHash)
                .SingleAsync();
            Assert.NotEqual(login.RefreshToken, storedHash);
            Assert.Equal(64, storedHash.Length);
        }

        var refreshResponse = await _client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new { refreshToken = login.RefreshToken });
        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);

        var refreshed = await refreshResponse.Content.ReadFromJsonAsync<RefreshResult>();
        Assert.NotNull(refreshed);
        Assert.NotEqual(login.RefreshToken, refreshed.RefreshToken);

        var replayResponse = await _client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new { refreshToken = login.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, replayResponse.StatusCode);

        using var oldAccessRequest = AuthenticatedPost(
            "/api/v1/admin/users",
            login.AccessToken,
            new { organizationId = seeded.OrganizationId });
        using var oldAccessResponse = await _client.SendAsync(oldAccessRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, oldAccessResponse.StatusCode);

        using var logoutRequest = AuthenticatedPost(
            "/api/v1/auth/logout",
            refreshed.AccessToken,
            new { refreshToken = refreshed.RefreshToken });
        using var logoutResponse = await _client.SendAsync(logoutRequest);
        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);

        using var revokedAccessRequest = AuthenticatedPost(
            "/api/v1/admin/users",
            refreshed.AccessToken,
            new { organizationId = seeded.OrganizationId });
        using var revokedAccessResponse = await _client.SendAsync(revokedAccessRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, revokedAccessResponse.StatusCode);
    }

    [SqlServerFact]
    public async Task Account_creation_requires_admin_scope_and_hashes_the_initial_password()
    {
        var admin = await CreateUserAsync("Administrator");
        var initialPassword = "Initial-Password-987!";
        var adminLogin = await LoginAsync(admin.Email, TestPassword);
        var requestBody = new
        {
            organizationId = admin.OrganizationId,
            email = $"created-{Guid.NewGuid():N}@example.test",
            username = $"created-{Guid.NewGuid():N}",
            fullName = "New Organization User",
            initialPassword,
            roleIds = new short[] { 2 }
        };

        using var authorizedRequest = AuthenticatedPost(
            "/api/v1/admin/users",
            adminLogin.AccessToken,
            requestBody);
        using var createdResponse = await _client.SendAsync(authorizedRequest);
        Assert.Equal(HttpStatusCode.Created, createdResponse.StatusCode);
        var createdBody = await createdResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain(initialPassword, createdBody, StringComparison.Ordinal);
        Assert.DoesNotContain("PasswordHash", createdBody, StringComparison.OrdinalIgnoreCase);

        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<UserAccount>>();
            var created = await context.UserAccounts
                .SingleAsync(account => account.Email == requestBody.email);
            Assert.NotEqual(initialPassword, created.PasswordHash);
            Assert.Equal(
                PasswordVerificationResult.Success,
                hasher.VerifyHashedPassword(created, created.PasswordHash, initialPassword));

            var roleNames = await (
                from assignment in context.UserOrganizationRoles
                join role in context.Roles on assignment.RoleId equals role.RoleId
                where assignment.UserId == created.UserId &&
                      assignment.OrganizationId == admin.OrganizationId
                select role.RoleName).ToListAsync();
            Assert.Equal(new[] { "Producer" }, roleNames);
        }

        var producer = await CreateUserAsync("Producer", admin.OrganizationId);
        var producerLogin = await LoginAsync(producer.Email, TestPassword);
        using var forbiddenRequest = AuthenticatedPost(
            "/api/v1/admin/users",
            producerLogin.AccessToken,
            requestBody);
        using var forbiddenResponse = await _client.SendAsync(forbiddenRequest);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenResponse.StatusCode);

        var otherOrganization = await CreateOrganizationAsync();
        var outOfScopeBody = new
        {
            organizationId = otherOrganization.OrganizationId,
            email = $"out-of-scope-{Guid.NewGuid():N}@example.test",
            username = (string?)null,
            fullName = "Out of Scope User",
            initialPassword,
            roleIds = new short[] { 2 }
        };
        using var outOfScopeRequest = AuthenticatedPost(
            "/api/v1/admin/users",
            adminLogin.AccessToken,
            outOfScopeBody);
        using var outOfScopeResponse = await _client.SendAsync(outOfScopeRequest);
        Assert.Equal(HttpStatusCode.Forbidden, outOfScopeResponse.StatusCode);
    }

    [SqlServerFact]
    public async Task Organization_and_batch_permissions_are_scoped_to_the_batch_owner()
    {
        var seeded = await CreateUserAsync("Producer");
        var otherOrganization = await CreateOrganizationAsync();
        var permissionCode = $"batch.read.{Guid.NewGuid():N}";
        long batchId;

        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var unit = new UnitOfMeasure
            {
                UnitCode = $"UT-{Guid.NewGuid():N}"[..23],
                UnitName = "Integration Test Unit",
                DecimalPrecision = 3
            };
            context.UnitsOfMeasure.Add(unit);
            await context.SaveChangesAsync();

            var category = new ProductCategory
            {
                CategoryCode = $"CAT-{Guid.NewGuid():N}",
                CategoryName = "Integration Test Category",
                GroupName = "TEST",
                DefaultUnitId = unit.UnitId
            };
            context.ProductCategories.Add(category);
            await context.SaveChangesAsync();

            var product = new Product
            {
                ProductCode = $"PROD-{Guid.NewGuid():N}",
                ProductName = "Integration Test Product",
                CategoryId = category.CategoryId,
                UnitId = unit.UnitId
            };
            var farm = new Farm
            {
                FarmCode = $"FARM-{Guid.NewGuid():N}",
                FarmName = "Integration Test Farm",
                OrganizationId = seeded.OrganizationId
            };
            context.Products.Add(product);
            context.Farms.Add(farm);
            await context.SaveChangesAsync();

            var batch = new Batch
            {
                BatchCode = $"BATCH-{Guid.NewGuid():N}",
                ProductId = product.ProductId,
                FarmId = farm.FarmId,
                OrganizationId = seeded.OrganizationId,
                InitialQuantity = 10,
                UnitId = unit.UnitId,
                LifecycleStatus = "PRODUCED",
                VerificationStatus = "UNVERIFIED",
                RecallStatus = "NONE",
                CreatedBy = seeded.UserId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            context.Batches.Add(batch);

            var permission = new Permission
            {
                PermissionCode = permissionCode,
                PermissionName = "Integration test batch read permission"
            };
            context.Permissions.Add(permission);
            await context.SaveChangesAsync();
            context.RolePermissions.Add(new RolePermission
            {
                RoleId = seeded.RoleId,
                PermissionId = permission.PermissionId
            });
            await context.SaveChangesAsync();
            batchId = batch.BatchId;
        }

        using (var scope = _factory.Services.CreateScope())
        {
            var access = scope.ServiceProvider.GetRequiredService<IAccessControlService>();
            Assert.True(await access.HasOrganizationRoleAsync(
                seeded.UserId,
                seeded.OrganizationId,
                "Producer",
                CancellationToken.None));
            Assert.False(await access.HasOrganizationRoleAsync(
                seeded.UserId,
                otherOrganization.OrganizationId,
                "Producer",
                CancellationToken.None));
            Assert.True(await access.HasOrganizationPermissionAsync(
                seeded.UserId,
                seeded.OrganizationId,
                permissionCode,
                CancellationToken.None));
            Assert.False(await access.HasOrganizationPermissionAsync(
                seeded.UserId,
                otherOrganization.OrganizationId,
                permissionCode,
                CancellationToken.None));
            Assert.True(await access.HasBatchPermissionAsync(
                seeded.UserId,
                batchId,
                permissionCode,
                CancellationToken.None));
            Assert.False(await access.HasBatchPermissionInOrganizationAsync(
                seeded.UserId,
                batchId,
                otherOrganization.OrganizationId,
                permissionCode,
                CancellationToken.None));

            var httpContext = new DefaultHttpContext();
            httpContext.Request.RouteValues["batchId"] = batchId.ToString();
            httpContext.Request.RouteValues["organizationId"] =
                seeded.OrganizationId.ToString();
            var requirement = new PermissionRequirement(permissionCode);
            var principal = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim("sub", seeded.UserId.ToString()) },
                "integration-test"));
            var handler = new PermissionAuthorizationHandler(
                access,
                new HttpContextAccessor { HttpContext = httpContext });
            var authorizationContext = new AuthorizationHandlerContext(
                new[] { requirement },
                principal,
                httpContext);

            await handler.HandleAsync(authorizationContext);
            Assert.True(authorizationContext.HasSucceeded);

            httpContext.Request.RouteValues["organizationId"] =
                otherOrganization.OrganizationId.ToString();
            var outOfScopeContext = new AuthorizationHandlerContext(
                new[] { new PermissionRequirement(permissionCode) },
                principal,
                httpContext);
            await handler.HandleAsync(outOfScopeContext);
            Assert.False(outOfScopeContext.HasSucceeded);
        }
    }

    [SqlServerFact]
    public async Task Disabled_accounts_and_expired_refresh_tokens_cannot_reuse_sessions()
    {
        var seeded = await CreateUserAsync("Producer");
        var login = await LoginAsync(seeded.Email, TestPassword);

        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var account = await context.UserAccounts.SingleAsync(
                item => item.UserId == seeded.UserId);
            account.Status = "LOCKED";
            await context.SaveChangesAsync();
        }

        using var disabledLogin = await _client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { login = seeded.Email, password = TestPassword });
        Assert.Equal(HttpStatusCode.Unauthorized, disabledLogin.StatusCode);

        using var disabledRefresh = await _client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new { refreshToken = login.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, disabledRefresh.StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var account = await context.UserAccounts.SingleAsync(
                item => item.UserId == seeded.UserId);
            account.Status = "ACTIVE";
            var token = await context.RefreshTokens.SingleAsync(
                item => item.UserId == seeded.UserId &&
                        item.TokenHash != login.RefreshToken);
            token.IssuedAt = DateTime.UtcNow.AddDays(-8);
            token.ExpiresAt = DateTime.UtcNow.AddDays(-1);
            await context.SaveChangesAsync();
        }

        using var expiredRefresh = await _client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new { refreshToken = login.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, expiredRefresh.StatusCode);

        using var expiredAccessRequest = AuthenticatedPost(
            "/api/v1/admin/users",
            login.AccessToken,
            new { organizationId = seeded.OrganizationId });
        using var expiredAccessResponse = await _client.SendAsync(expiredAccessRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, expiredAccessResponse.StatusCode);
    }

    [SqlServerFact]
    public async Task Consumer_role_uses_public_access_without_an_internal_login()
    {
        var consumer = await CreateUserAsync("Consumer");

        using var response = await _client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { login = consumer.Email, password = TestPassword });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [SqlServerFact]
    public async Task Concurrent_refresh_requests_cannot_both_rotate_one_token()
    {
        var seeded = await CreateUserAsync("Producer");
        var login = await LoginAsync(seeded.Email, TestPassword);

        var refreshRequests = new[]
        {
            _client.PostAsJsonAsync(
                "/api/v1/auth/refresh",
                new { refreshToken = login.RefreshToken }),
            _client.PostAsJsonAsync(
                "/api/v1/auth/refresh",
                new { refreshToken = login.RefreshToken })
        };
        using var firstResponse = await refreshRequests[0];
        using var secondResponse = await refreshRequests[1];
        var statuses = new[] { firstResponse.StatusCode, secondResponse.StatusCode };

        Assert.Single(statuses, status => status == HttpStatusCode.OK);
        Assert.Single(statuses, status => status == HttpStatusCode.Unauthorized);
    }

    private async Task<LoginResult> LoginAsync(string email, string password)
    {
        using var response = await _client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { login = email, password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<LoginResult>())!;
    }

    private async Task<SeededUser> CreateUserAsync(
        string roleName,
        long? existingOrganizationId = null)
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await context.Database.MigrateAsync();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<UserAccount>>();

        var organization = existingOrganizationId.HasValue
            ? await context.Organizations.SingleAsync(
                item => item.OrganizationId == existingOrganizationId.Value)
            : await CreateOrganizationAsync(context);
        var role = await context.Roles.SingleAsync(item => item.RoleName == roleName);
        var email = $"{roleName.ToLowerInvariant()}-{Guid.NewGuid():N}@example.test";
        var user = new UserAccount
        {
            Email = email,
            Username = $"user-{Guid.NewGuid():N}",
            FullName = $"Integration {roleName}",
            Status = "ACTIVE",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        user.PasswordHash = hasher.HashPassword(user, TestPassword);
        context.UserAccounts.Add(user);
        await context.SaveChangesAsync();

        context.OrganizationMembers.Add(new OrganizationMember
        {
            OrganizationId = organization.OrganizationId,
            UserId = user.UserId,
            MemberStatus = "ACTIVE",
            JoinedAt = DateTime.UtcNow
        });
        context.UserOrganizationRoles.Add(new UserOrganizationRole
        {
            OrganizationId = organization.OrganizationId,
            UserId = user.UserId,
            RoleId = role.RoleId,
            IsActive = true,
            GrantedBy = user.UserId,
            GrantedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        return new SeededUser(
            user.UserId,
            organization.OrganizationId,
            role.RoleId,
            email,
            user.PasswordHash);
    }

    private async Task<Organization> CreateOrganizationAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await CreateOrganizationAsync(context);
    }

    private static async Task<Organization> CreateOrganizationAsync(ApplicationDbContext context)
    {
        var organization = new Organization
        {
            OrganizationCode = $"IT-{Guid.NewGuid():N}",
            OrganizationName = $"Integration {Guid.NewGuid():N}",
            OrganizationType = "TEST",
            Status = "ACTIVE",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        context.Organizations.Add(organization);
        await context.SaveChangesAsync();
        return organization;
    }

    private static HttpRequestMessage AuthenticatedPost(
        string path,
        string accessToken,
        object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return request;
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private sealed record SeededUser(
        long UserId,
        long OrganizationId,
        short RoleId,
        string Email,
        string PasswordHash);
}
