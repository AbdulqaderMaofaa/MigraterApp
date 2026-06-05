using Microsoft.Extensions.DependencyInjection;
using Migrix.Application.Interfaces;
using Migrix.Infrastructure.ApiIntegration;
using Migrix.Infrastructure.DataAccess;
using Migrix.Infrastructure.ExcelProcessing;
using Migrix.Infrastructure.FileExport;
using Migrix.Infrastructure.Learning;
using Migrix.Infrastructure.Logging;
using Migrix.Infrastructure.Repositories;
using Migrix.Infrastructure.Storage;

namespace Migrix.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services,
        string? apiBaseUrl = null)
    {
        services.AddSingleton<IErpApiConfiguration>(sp =>
        {
            var config = new ErpApiConfiguration();
            if (!string.IsNullOrWhiteSpace(apiBaseUrl))
                config.SetBaseUrl(apiBaseUrl);
            return config;
        });
        services.AddSingleton<IConnectionStringFactory, ConnectionStringFactory>();

        services.AddScoped<IDataExtractor, LegacyDataExtractor>();
        services.AddScoped<IDataTransformer, DataTransformer>();
        services.AddScoped<ILegacyDatabaseFactory, LegacyDatabaseFactory>();
        services.AddScoped<IExcelTemplateService, ExcelTemplateService>();
        services.AddScoped<IExcelPopulator, ExcelPopulator>();
        services.AddScoped<IFileExportService, FileExportService>();
        services.AddScoped<IApiUploadService, ApiUploadService>();
        services.AddScoped<IMigrationJobRepository, MigrationJobRepository>();

        services.AddSingleton<IMigrationLogger>(sp =>
        {
            var storage = sp.GetRequiredService<IStorageService>();
            return new SerilogMigrationLogger(storage);
        });

        // Register a simple retry handler for transient HTTP errors
        services.AddTransient<RetryHandler>();

        services.AddHttpClient("ErpApi", client =>
        {
            client.Timeout = TimeSpan.FromMinutes(5);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
        })
        .AddHttpMessageHandler<RetryHandler>();

        // Expose the API client via an interface for easier testing
        services.AddScoped<IErpApiClient, ErpApiClient>();
        services.AddSingleton<IErpAuthService, ErpAuthService>();

        services.AddScoped<ExcelTemplateValidator>();

        services.AddSingleton<IAssistantService, AssistantService>();
        services.AddSingleton<IStorageService, StorageService>();
        services.AddSingleton<IAppSettingsService, AppSettingsService>();
        services.AddSingleton<ISchemaCacheService, SchemaCacheService>();

        return services;
    }
}
