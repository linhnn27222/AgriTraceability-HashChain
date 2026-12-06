using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AgriTraceability.Application.DTOs;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace AgriTraceability.Infrastructure.Authentication;

public sealed class JwtTokenService(IOptions<JwtOptions> options)
{
    public (string Token, DateTime ExpiresAt) CreateAccessToken(
        AuthenticatedUserDto user,
        long sessionId,
        IReadOnlyCollection<(long OrganizationId, string PermissionCode)> permissions)
    {
        var now = DateTime.UtcNow;
        var expiresAt = now.AddMinutes(options.Value.AccessTokenMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new("sid", sessionId.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(JwtRegisteredClaimNames.Name, user.FullName)
        };

        foreach (var role in user.Roles.Distinct(StringComparer.Ordinal))
        {
            claims.Add(new Claim("role", role));
        }

        foreach (var organization in user.Organizations)
        {
            claims.Add(new Claim("org_id", organization.OrganizationId.ToString()));
            foreach (var role in organization.Roles.Distinct(StringComparer.Ordinal))
            {
                claims.Add(new Claim("org_role", $"{organization.OrganizationId}:{role}"));
            }
        }

        foreach (var permission in permissions.Distinct())
        {
            claims.Add(new Claim(
                "org_permission",
                $"{permission.OrganizationId}:{permission.PermissionCode}"));
        }

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Value.SecretKey)),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: options.Value.Issuer,
            audience: options.Value.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAt,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
