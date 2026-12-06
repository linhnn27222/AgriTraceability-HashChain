using System.Data;
using System.Security.Cryptography;
using System.Text;
using AgriTraceability.Application.DTOs;
using AgriTraceability.Application.Interfaces;
using AgriTraceability.Domain.Entities;
using AgriTraceability.Infrastructure.Persistence.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AgriTraceability.Infrastructure.Authentication;

public sealed class AuthenticationService(
    ApplicationDbContext context,
    IPasswordHasher<UserAccount> passwordHasher,
    JwtTokenService jwtTokenService,
    IOptions<JwtOptions> options) : IAuthenticationService
{
    private static readonly UserAccount DummyUser = new();
    private static readonly string DummyPasswordHash =
        new PasswordHasher<UserAccount>().HashPassword(
            DummyUser,
            Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));

    public async Task<LoginResult?> LoginAsync(
        string login,
        string password,
        CancellationToken cancellationToken)
    {
        var normalizedLogin = login.Trim().ToUpperInvariant();
        var matches = await context.UserAccounts
            .Where(account =>
                account.Email.ToUpper() == normalizedLogin ||
                account.Username != null && account.Username.ToUpper() == normalizedLogin)
            .Take(2)
            .ToListAsync(cancellationToken);
        if (matches.Count != 1)
        {
            _ = passwordHasher.VerifyHashedPassword(DummyUser, DummyPasswordHash, password);
            return null;
        }

        var user = matches[0];
        var passwordVerification = passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            password);
        if (passwordVerification == PasswordVerificationResult.Failed ||
            user.Status != "ACTIVE")
        {
            return null;
        }

        var userContext = await LoadUserContextAsync(user, cancellationToken);
        if (!CanSignIn(userContext.User))
        {
            return null;
        }

        var now = DateTime.UtcNow;
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        if (passwordVerification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, password);
        }

        user.LastLoginAt = now;
        user.UpdatedAt = now;

        var rawRefreshToken = CreateRefreshToken();
        var refreshToken = new RefreshToken
        {
            UserId = user.UserId,
            TokenHash = HashRefreshToken(rawRefreshToken),
            IssuedAt = now,
            ExpiresAt = now.AddDays(options.Value.RefreshTokenDays)
        };
        context.RefreshTokens.Add(refreshToken);
        await context.SaveChangesAsync(cancellationToken);

        var token = jwtTokenService.CreateAccessToken(
            userContext.User,
            refreshToken.RefreshTokenId,
            userContext.Permissions);

        await transaction.CommitAsync(cancellationToken);
        return new LoginResult(
            token.Token,
            token.ExpiresAt,
            rawRefreshToken,
            userContext.User);
    }

    public async Task<RefreshResult?> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken)
    {
        var tokenHash = HashRefreshToken(refreshToken);
        await using var transaction = await context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var current = await context.RefreshTokens
            .FromSqlInterpolated(
                $"SELECT * FROM [RefreshToken] WITH (UPDLOCK, ROWLOCK) WHERE [TokenHash] = {tokenHash}")
            .SingleOrDefaultAsync(cancellationToken);
        var now = DateTime.UtcNow;

        if (current is null ||
            current.RevokedAt.HasValue ||
            current.ExpiresAt <= now)
        {
            return null;
        }

        var user = await context.UserAccounts.SingleOrDefaultAsync(
            account => account.UserId == current.UserId,
            cancellationToken);
        if (user is null || user.Status != "ACTIVE")
        {
            return null;
        }

        var userContext = await LoadUserContextAsync(user, cancellationToken);
        if (!CanSignIn(userContext.User))
        {
            return null;
        }

        var rawRefreshToken = CreateRefreshToken();
        var replacement = new RefreshToken
        {
            UserId = user.UserId,
            TokenHash = HashRefreshToken(rawRefreshToken),
            IssuedAt = now,
            ExpiresAt = now.AddDays(options.Value.RefreshTokenDays)
        };

        current.RevokedAt = now;
        context.RefreshTokens.Add(replacement);
        await context.SaveChangesAsync(cancellationToken);

        current.ReplacedByTokenId = replacement.RefreshTokenId;
        await context.SaveChangesAsync(cancellationToken);

        var token = jwtTokenService.CreateAccessToken(
            userContext.User,
            replacement.RefreshTokenId,
            userContext.Permissions);

        await transaction.CommitAsync(cancellationToken);
        return new RefreshResult(token.Token, token.ExpiresAt, rawRefreshToken);
    }

    public async Task<bool> LogoutAsync(
        long userId,
        long sessionId,
        string refreshToken,
        CancellationToken cancellationToken)
    {
        var tokenHash = HashRefreshToken(refreshToken);
        await using var transaction = await context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var token = await context.RefreshTokens
            .FromSqlInterpolated(
                $"SELECT * FROM [RefreshToken] WITH (UPDLOCK, ROWLOCK) WHERE [TokenHash] = {tokenHash}")
            .SingleOrDefaultAsync(cancellationToken);

        if (token is null ||
            token.UserId != userId ||
            token.RefreshTokenId != sessionId ||
            token.RevokedAt.HasValue)
        {
            return false;
        }

        token.RevokedAt = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public Task<bool> IsSessionActiveAsync(
        long userId,
        long sessionId,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var hasInternalRole =
            from member in context.OrganizationMembers
            join assignment in context.UserOrganizationRoles
                on new { member.OrganizationId, member.UserId }
                equals new { assignment.OrganizationId, assignment.UserId }
            join role in context.Roles
                on assignment.RoleId equals role.RoleId
            join organization in context.Organizations
                on member.OrganizationId equals organization.OrganizationId
            where member.UserId == userId &&
                  member.MemberStatus == "ACTIVE" &&
                  assignment.IsActive &&
                  role.IsActive &&
                  role.RoleName != "Consumer" &&
                  organization.Status == "ACTIVE"
            select role.RoleId;

        return (
            from token in context.RefreshTokens
            join account in context.UserAccounts on token.UserId equals account.UserId
            where token.UserId == userId &&
                  token.RefreshTokenId == sessionId &&
                  token.RevokedAt == null &&
                  token.ExpiresAt > now &&
                  account.Status == "ACTIVE" &&
                  hasInternalRole.Any()
            select token.RefreshTokenId)
            .AnyAsync(cancellationToken);
    }

    private async Task<(AuthenticatedUserDto User, IReadOnlyCollection<(long OrganizationId, string PermissionCode)> Permissions)>
        LoadUserContextAsync(UserAccount user, CancellationToken cancellationToken)
    {
        var roleAssignments = await (
            from member in context.OrganizationMembers
            join assignment in context.UserOrganizationRoles
                on new { member.OrganizationId, member.UserId }
                equals new { assignment.OrganizationId, assignment.UserId }
            join organization in context.Organizations
                on member.OrganizationId equals organization.OrganizationId
            join role in context.Roles
                on assignment.RoleId equals role.RoleId
            where member.UserId == user.UserId &&
                  member.MemberStatus == "ACTIVE" &&
                  assignment.IsActive &&
                  role.IsActive &&
                  organization.Status == "ACTIVE"
            select new
            {
                organization.OrganizationId,
                organization.OrganizationName,
                role.RoleName
            }).ToListAsync(cancellationToken);

        var organizations = roleAssignments
            .GroupBy(assignment => new
            {
                assignment.OrganizationId,
                assignment.OrganizationName
            })
            .Select(group => new OrganizationRoleDto(
                group.Key.OrganizationId,
                group.Key.OrganizationName,
                group.Select(assignment => assignment.RoleName)
                    .Distinct(StringComparer.Ordinal)
                    .OrderBy(role => role, StringComparer.Ordinal)
                    .ToArray()))
            .OrderBy(organization => organization.OrganizationId)
            .ToArray();

        var permissions = await (
            from member in context.OrganizationMembers
            join assignment in context.UserOrganizationRoles
                on new { member.OrganizationId, member.UserId }
                equals new { assignment.OrganizationId, assignment.UserId }
            join role in context.Roles
                on assignment.RoleId equals role.RoleId
            join rolePermission in context.RolePermissions
                on role.RoleId equals rolePermission.RoleId
            join permission in context.Permissions
                on rolePermission.PermissionId equals permission.PermissionId
            join organization in context.Organizations
                on member.OrganizationId equals organization.OrganizationId
            where member.UserId == user.UserId &&
                  member.MemberStatus == "ACTIVE" &&
                  assignment.IsActive &&
                  role.IsActive &&
                  organization.Status == "ACTIVE"
            select new
            {
                member.OrganizationId,
                permission.PermissionCode
            }).ToListAsync(cancellationToken);

        var userRoles = organizations
            .SelectMany(organization => organization.Roles)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(role => role, StringComparer.Ordinal)
            .ToArray();

        return (
            new AuthenticatedUserDto(
                user.UserId,
                user.Email,
                user.Username,
                user.FullName,
                userRoles,
                organizations),
            permissions.Select(permission => (permission.OrganizationId, permission.PermissionCode))
                .Distinct()
                .ToArray());
    }

    private static string CreateRefreshToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(64))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static string HashRefreshToken(string refreshToken)
    {
        return Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
    }

    private static bool CanSignIn(AuthenticatedUserDto user)
    {
        return user.Roles.Any(role => role != "Consumer");
    }
}
