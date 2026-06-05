using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Migrix.Wpf.Services;
using Migrix.Wpf.ViewModels;

namespace Migrix.Wpf.Views;

public partial class MainWindow : Window
{
    private readonly QuickAccessService _quickAccess;

    public MainWindow(
        MainViewModel viewModel,
        INavigationService navigation,
        QuickAccessService quickAccess,
        WelcomeView welcomeView,
        DataSourceConfigView dataSourceView,
        DataPreviewView dataPreviewView,
        MappingConfigView mappingConfigView,
        TemplateSelectionView templateSelectionView,
        ExportOptionsView exportOptionsView,
        MigrationProgressView migrationProgressView,
        MigrationResultView migrationResultView,
        ImportHistoryView importHistoryView,
        StorageSettingsView storageSettingsView,
        SettingsView settingsView)
    {
        InitializeComponent();
        DataContext = viewModel;
        _quickAccess = quickAccess;

        navigation.Initialize(MainContent);
        navigation.Register(AppPage.Welcome, () => welcomeView);
        navigation.Register(AppPage.DataSource, () => dataSourceView);
        navigation.Register(AppPage.DataPreview, () => dataPreviewView);
        navigation.Register(AppPage.Mapping, () => mappingConfigView);
        navigation.Register(AppPage.Template, () => templateSelectionView);
        navigation.Register(AppPage.Export, () => exportOptionsView);
        navigation.Register(AppPage.Progress, () => migrationProgressView);
        navigation.Register(AppPage.Result, () => migrationResultView);
        navigation.Register(AppPage.History, () => importHistoryView);
        navigation.Register(AppPage.Storage, () => storageSettingsView);
        navigation.Register(AppPage.Settings, () => settingsView);

        navigation.Register<WelcomeView>(() => welcomeView);
        navigation.Register<DataSourceConfigView>(() => dataSourceView);
        navigation.Register<DataPreviewView>(() => dataPreviewView);
        navigation.Register<MappingConfigView>(() => mappingConfigView);
        navigation.Register<TemplateSelectionView>(() => templateSelectionView);
        navigation.Register<ExportOptionsView>(() => exportOptionsView);
        navigation.Register<MigrationProgressView>(() => migrationProgressView);
        navigation.Register<MigrationResultView>(() => migrationResultView);
        navigation.Register<ImportHistoryView>(() => importHistoryView);
        navigation.Register<StorageSettingsView>(() => storageSettingsView);
        navigation.Register<SettingsView>(() => settingsView);

        navigation.NavigateTo(AppPage.Welcome);
    }

    private void QuickSearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        var query = QuickSearchBox.Text;
        var results = _quickAccess.Search(query).ToList();

        QuickAccessList.ItemsSource = results;
        QuickAccessPopup.IsOpen = results.Count > 0 && query.Length > 0;
    }

    private void QuickSearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Down && QuickAccessList.HasItems)
        {
            QuickAccessList.Focus();
            QuickAccessList.SelectedIndex = 0;
        }
        else if (e.Key == Key.Escape)
        {
            QuickAccessPopup.IsOpen = false;
            QuickSearchBox.Text = "";
        }
        else if (e.Key == Key.Enter && QuickAccessList.SelectedItem is QuickAccessItem selected)
        {
            _quickAccess.NavigateTo(selected);
            CloseQuickAccess();
        }
    }

    private void QuickSearchBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (!QuickAccessList.IsKeyboardFocusWithin)
            QuickAccessPopup.IsOpen = false;
    }

    private void QuickAccessList_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (QuickAccessList.SelectedItem is QuickAccessItem selected)
        {
            _quickAccess.NavigateTo(selected);
            CloseQuickAccess();
        }
    }

    private void CloseQuickAccess()
    {
        QuickAccessPopup.IsOpen = false;
        QuickSearchBox.Text = "";
    }
}
