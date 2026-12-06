using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Identity;
using AgriTraceability.Application.Interfaces;
using AgriTraceability.Infrastructure.Catalog;
using AgriTraceability.Domain.Entities;
using AgriTraceability.Infrastructure.Authentication;
using AgriTraceability.Infrastructure.Authorization;
using AgriTraceability.Infrastructure.Persistence.Context;
using AgriTraceability.Infrastructure.Persistence.Repositories;
using AgriTraceability.Infrastructure.HashChain;
using AgriTraceability.Infrastructure.Integrity;
using AgriTraceability.Infrastructure.Stage4;
using AgriTraceability.Infrastructure.Transfer;

namespace AgriTraceability.Infrastructure.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("SqlServer");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "The SQL Server connection string must be configured at ConnectionStrings:SqlServer.");
        }

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString));
        services.AddScoped<IPasswordHasher<UserAccount>, PasswordHasher<UserAccount>>();
        services.AddScoped<JwtTokenService>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IAccessControlService, AccessControlService>();
        services.AddScoped<IAccountManagementService, AccountManagementService>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<IBatchService, BatchQueryService>();
        services.AddScoped<IBatchWriteService, BatchWriteService>();
        services.AddScoped<IHashService, Sha256HashService>();
        services.AddScoped<IHashChainService, HashChainService>();
        services.AddScoped<IIntegrityVerificationService, IntegrityVerificationService>();
        services.AddScoped<IPublicTraceService, PublicTraceService>();
        services.AddScoped<IRecoveryService, RecoveryService>();
        services.AddScoped<IStage4EventGateService, EventGateService>();
        services.AddScoped<ILateEventService, LateEventService>();
        services.AddScoped<ITransferService, TransferService>();
        services.AddScoped<IStage4ProcessingService, ProcessingService>();
        services.AddScoped<IRecallService, RecallService>();
        services.AddScoped<IShipmentService, ShipmentService>();
        services.AddScoped<ICheckpointService, CheckpointService>();
        services.Configure<MinioCheckpointOptions>(options =>
        {
            var section = configuration.GetSection(MinioCheckpointOptions.SectionName);
            options.Endpoint = section["Endpoint"] ?? string.Empty;
            options.Bucket = section["Bucket"] ?? string.Empty;
            options.AccessKey = section["AccessKey"] ?? string.Empty;
            options.SecretKey = section["SecretKey"] ?? string.Empty;
            options.UseSsl = bool.TryParse(section["UseSsl"], out var useSsl) && useSsl;
        });
        services.AddScoped<ICheckpointStore, MinioCheckpointStore>();

        return services;
    }
}
