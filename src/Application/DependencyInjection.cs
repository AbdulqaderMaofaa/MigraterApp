using Microsoft.Extensions.DependencyInjection;
using Migrix.Application.Interfaces;
using Migrix.Application.Services;

namespace Migrix.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddSingleton<IMigrationSourceRegistry, MigrationSourceRegistry>();
        services.AddScoped<IMigrationEngine, MigrationEngine>();
        services.AddScoped<IMappingConfigurationService, MappingConfigurationService>();
        services.AddScoped<IValidationService, ValidationService>();

        return services;
    }
}
