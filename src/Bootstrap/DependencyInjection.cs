using Microsoft.Extensions.DependencyInjection;
using AppServices = Migrix.Application.DependencyInjection;
using InfraServices = Migrix.Infrastructure.DependencyInjection;

namespace Migrix.Bootstrap;

public static class DependencyInjection
{
    public static IServiceCollection AddMigrixBackend(this IServiceCollection services,
        string? apiBaseUrl = null)
    {
        AppServices.AddApplicationServices(services);
        InfraServices.AddInfrastructureServices(services, apiBaseUrl);
        return services;
    }
}
