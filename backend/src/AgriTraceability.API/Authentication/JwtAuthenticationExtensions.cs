using System.IdentityModel.Tokens.Jwt;
using System.Text;
using AgriTraceability.API.Authorization;
using AgriTraceability.Application.Interfaces;
using AgriTraceability.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;

namespace AgriTraceability.API.Authentication;

public static class JwtAuthenticationExtensions
{
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwtOptions = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
            ?? new JwtOptions();

        if (string.IsNullOrWhiteSpace(jwtOptions.Issuer) ||
            string.IsNullOrWhiteSpace(jwtOptions.Audience) ||
            string.IsNullOrWhiteSpace(jwtOptions.SecretKey) ||
            Encoding.UTF8.GetByteCount(jwtOptions.SecretKey) < 32 ||
            jwtOptions.AccessTokenMinutes <= 0 ||
            jwtOptions.RefreshTokenDays <= 0)
        {
            throw new InvalidOperationException(
                "JWT configuration requires an issuer, audience, a secret key of at least 32 bytes, and positive token lifetimes.");
        }

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateOnStart();

        services.AddHttpContextAccessor();
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtOptions.SecretKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = JwtRegisteredClaimNames.Name,
                    RoleClaimType = "role"
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var subject = context.Principal?
                            .FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
                        var sessionIdValue = context.Principal?.FindFirst("sid")?.Value;
                        if (!long.TryParse(subject, out var userId) ||
                            !long.TryParse(sessionIdValue, out var sessionId))
                        {
                            context.Fail("The access token is missing its session identity.");
                            return;
                        }

                        var authenticationService = context.HttpContext.RequestServices
                            .GetRequiredService<IAuthenticationService>();
                        if (!await authenticationService.IsSessionActiveAsync(
                                userId,
                                sessionId,
                                context.HttpContext.RequestAborted))
                        {
                            context.Fail("The access token session is no longer active.");
                        }
                    }
                };
            });

        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
        });

        return services;
    }
}
