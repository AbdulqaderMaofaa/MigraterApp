using System.Windows;
using Migrix.Wpf.Services;
using Migrix.Wpf.ViewModels;

namespace Migrix.Wpf.Views;

public partial class MainWindow : Window
{
    public MainWindow(
        MainViewModel viewModel,
        NavigationService navigation,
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

        navigation.Initialize(MainContent);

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

        navigation.NavigateTo<WelcomeView>();
    }
}