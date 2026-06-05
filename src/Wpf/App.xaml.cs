using System.Globalization;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Migrix.Application.Interfaces;
using Migrix.Bootstrap;
using Migrix.Wpf.Services;
using Migrix.Wpf.ViewModels;
using Migrix.Wpf.Views;

namespace Migrix.Wpf;

public partial class App : System.Windows.Application
{
    private readonly IHost _host;

    public App()
    {
        _host = Host.CreateDefaultBuilder()
            .ConfigureServices((context, services) =>
            {
                services.AddMigrixBackend();

                services.AddSingleton<INavigationService, NavigationService>();
                services.AddSingleton<NavigationService>();
                services.AddSingleton<IDialogService, DialogService>();
                services.AddSingleton<DialogService>();
                services.AddSingleton<LocalizationService>();
                services.AddSingleton<QuickAccessService>();

                services.AddSingleton<GlobalExceptionHandler>();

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

        // Initialize global exception handler early so it can catch startup exceptions
        try
        {
            var globalHandler = _host.Services.GetService<GlobalExceptionHandler>();
            globalHandler?.Initialize();
            if (globalHandler != null)
                ViewModelBase.SetCommandExceptionHandler(globalHandler.NotifyCommandException);
        }
        catch { }
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        // Keep async void override (WPF), but guard against unhandled exceptions
        try
        {
            await _host.StartAsync().ConfigureAwait(false);

            Thread.CurrentThread.CurrentUICulture = new CultureInfo("ar-SA");
            Thread.CurrentThread.CurrentCulture = new CultureInfo("ar-SA");

            var storage = _host.Services.GetRequiredService<IStorageService>();
            await storage.InitializeAsync().ConfigureAwait(false);

            var appSettings = _host.Services.GetRequiredService<IAppSettingsService>();
            await appSettings.LoadAsync().ConfigureAwait(false);

            var erpAuth = _host.Services.GetRequiredService<IErpAuthService>();
            await erpAuth.RestoreSessionAsync().ConfigureAwait(false);

            var quickAccess = _host.Services.GetRequiredService<QuickAccessService>();
            quickAccess.Register("Welcome", "الترحيب", AppPage.Welcome);
            quickAccess.Register("Data Source", "مصدر البيانات", AppPage.DataSource);
            quickAccess.Register("Data Preview", "معاينة البيانات", AppPage.DataPreview);
            quickAccess.Register("Field Mapping", "تعيين الحقول", AppPage.Mapping);
            quickAccess.Register("Template", "اختيار القالب", AppPage.Template);
            quickAccess.Register("Export Options", "خيارات التصدير", AppPage.Export);
            quickAccess.Register("Migration Progress", "تقدم الترحيل", AppPage.Progress);
            quickAccess.Register("Migration Result", "النتيجة", AppPage.Result);
            quickAccess.Register("Import History", "سجل الترحيلات", AppPage.History);
            quickAccess.Register("Storage Settings", "إعدادات التخزين", AppPage.Storage);
            quickAccess.Register("Settings", "الإعدادات", AppPage.Settings);

            var mainWindow = _host.Services.GetRequiredService<MainWindow>();
            mainWindow.Show();
        }
        catch (Exception ex)
        {
            try
            {
                var logger = _host?.Services?.GetService<IMigrationLogger>();
                logger?.LogError($"Unhandled startup error: {ex.Message}", nameof(App), ex.ToString());
            }
            catch { }

            // Re-throw on debug to surface the issue, otherwise swallow to avoid crash.
#if DEBUG
            throw;
#endif
        }
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        try
        {
            await _host.StopAsync().ConfigureAwait(false);
            _host.Dispose();
        }
        catch (Exception ex)
        {
            try
            {
                var logger = _host?.Services?.GetService<IMigrationLogger>();
                logger?.LogError($"Unhandled exit error: {ex.Message}", nameof(App), ex.ToString());
            }
            catch { }

#if DEBUG
            throw;
#endif
        }
    }
}