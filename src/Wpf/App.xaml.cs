using System.Globalization;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Migrix.Application.Interfaces;
using Migrix.Infrastructure;
using Migrix.Wpf.Services;
using Migrix.Wpf.ViewModels;
using Migrix.Wpf.Views;
using AppServices = Migrix.Application.DependencyInjection;

namespace Migrix.Wpf;

public partial class App : System.Windows.Application
{
    private readonly IHost _host;

    public App()
    {
        _host = Host.CreateDefaultBuilder()
            .ConfigureServices((context, services) =>
            {
                AppServices.AddApplicationServices(services);
                services.AddInfrastructureServices("https://stg.api.getyusr.com");

                services.AddSingleton<NavigationService>();
                services.AddSingleton<DialogService>();
                services.AddSingleton<LocalizationService>();

                services.AddSingleton<MainViewModel>();
                services.AddTransient<WelcomeViewModel>();
                services.AddTransient<DataSourceConfigViewModel>();
                services.AddTransient<DataPreviewViewModel>();
                services.AddTransient<MappingConfigViewModel>();
                services.AddTransient<TemplateSelectionViewModel>();
                services.AddTransient<ExportOptionsViewModel>();
                services.AddTransient<MigrationProgressViewModel>();
                services.AddTransient<MigrationResultViewModel>();
                services.AddTransient<ImportHistoryViewModel>();
                services.AddTransient<StorageSettingsViewModel>();
                services.AddTransient<SettingsViewModel>();

                services.AddTransient<MainWindow>();
                services.AddTransient<WelcomeView>();
                services.AddTransient<DataSourceConfigView>();
                services.AddTransient<DataPreviewView>();
                services.AddTransient<MappingConfigView>();
                services.AddTransient<TemplateSelectionView>();
                services.AddTransient<ExportOptionsView>();
                services.AddTransient<MigrationProgressView>();
                services.AddTransient<MigrationResultView>();
                services.AddTransient<ImportHistoryView>();
                services.AddTransient<StorageSettingsView>();
                services.AddTransient<SettingsView>();
            })
            .Build();
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        await _host.StartAsync();

        Thread.CurrentThread.CurrentUICulture = new CultureInfo("ar-SA");
        Thread.CurrentThread.CurrentCulture = new CultureInfo("ar-SA");

        var storage = _host.Services.GetRequiredService<IStorageService>();
        await storage.InitializeAsync();

        var appSettings = _host.Services.GetRequiredService<IAppSettingsService>();
        await appSettings.LoadAsync();

        var erpAuth = _host.Services.GetRequiredService<IErpAuthService>();
        await erpAuth.RestoreSessionAsync();

        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        await _host.StopAsync();
        _host.Dispose();
    }
}