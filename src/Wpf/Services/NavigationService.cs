using System.Windows.Controls;
using Migrix.Wpf.Views;

namespace Migrix.Wpf.Services;

public sealed class NavigationService : INavigationService
{
    private readonly Dictionary<AppPage, Func<UserControl>> _pages = [];
    private readonly Dictionary<Type, Func<UserControl>> _views = [];
    private ContentControl? _host;

    public event Action<AppPage>? NavigationChanged;

    public void Initialize(ContentControl host) => _host = host;

    public void Register(AppPage page, Func<UserControl> factory) => _pages[page] = factory;

    public void Register<TView>(Func<UserControl> factory) where TView : UserControl
        => _views[typeof(TView)] = factory;

    public void NavigateTo(AppPage page)
    {
        EnsureHost();
        if (!_pages.TryGetValue(page, out var factory))
            throw new KeyNotFoundException($"Page '{page}' is not registered.");

        _host!.Content = factory();
        NavigationChanged?.Invoke(page);
    }

    public void NavigateTo<TView>() where TView : UserControl
    {
        EnsureHost();
        if (!_views.TryGetValue(typeof(TView), out var factory))
            throw new KeyNotFoundException($"View '{typeof(TView).Name}' is not registered.");

        _host!.Content = factory();
    }

    public void NavigateTo(Type viewType)
    {
        EnsureHost();
        if (!_views.TryGetValue(viewType, out var factory))
            throw new KeyNotFoundException($"View '{viewType.Name}' is not registered.");

        _host!.Content = factory();
    }

    private void EnsureHost()
    {
        if (_host == null)
            throw new InvalidOperationException("Navigation host not initialized.");
    }

    public static AppPage? ToAppPage(Type viewType) => viewType.Name switch
    {
        nameof(WelcomeView) => AppPage.Welcome,
        nameof(DataSourceConfigView) => AppPage.DataSource,
        nameof(DataPreviewView) => AppPage.DataPreview,
        nameof(MappingConfigView) => AppPage.Mapping,
        nameof(TemplateSelectionView) => AppPage.Template,
        nameof(ExportOptionsView) => AppPage.Export,
        nameof(MigrationProgressView) => AppPage.Progress,
        nameof(MigrationResultView) => AppPage.Result,
        nameof(ImportHistoryView) => AppPage.History,
        nameof(StorageSettingsView) => AppPage.Storage,
        nameof(SettingsView) => AppPage.Settings,
        _ => null
    };
}
