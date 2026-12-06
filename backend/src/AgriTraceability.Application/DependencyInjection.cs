using Microsoft.Extensions.DependencyInjection;

namespace AgriTraceability.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        return services;
    }
}
