using System.Collections.ObjectModel;
using System.Windows.Input;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Wpf.Services;
using Migrix.Wpf.Views;

namespace Migrix.Wpf.ViewModels;

public sealed class WelcomeViewModel : ViewModelBase
{
    private readonly NavigationService _navigation;
    private readonly IAssistantService _assistant;

    public ObservableCollection<ImportHistoryDto> RecentActivities { get; } = [];

    private bool _hasRecentActivities;
    public bool HasRecentActivities
    {
        get => _hasRecentActivities;
        set => SetProperty(ref _hasRecentActivities, value);
    }

    public ICommand StartNewMigrationCommand { get; }
    public ICommand LoadLastJobCommand { get; }
    public ICommand ViewLogsCommand { get; }
    public ICommand GoToSettingsCommand { get; }
    public ICommand NavigateToHistoryCommand { get; }

    public WelcomeViewModel(NavigationService navigation, IAssistantService assistant)
    {
        _navigation = navigation;
        _assistant = assistant;

        StartNewMigrationCommand = new RelayCommand(_ => StartNewMigration());
        LoadLastJobCommand = new RelayCommand(_ => LoadLastJob());
        ViewLogsCommand = new RelayCommand(_ => ViewLogs());
        GoToSettingsCommand = new RelayCommand(_ => GoToSettings());
        NavigateToHistoryCommand = new RelayCommand(_ => _navigation.NavigateTo<ImportHistoryView>());
    }

    public async Task LoadRecentAsync()
    {
        try
        {
            var history = await _assistant.GetImportHistoryAsync();
            RecentActivities.Clear();
            foreach (var item in history.Take(5))
                RecentActivities.Add(item);
            HasRecentActivities = RecentActivities.Count > 0;
        }
        catch
        {
            HasRecentActivities = false;
        }
    }

    private void GoToSettings()
    {
        _navigation.NavigateTo(typeof(Views.SettingsView));
    }

    private void StartNewMigration()
    {
        _navigation.NavigateTo<DataSourceConfigView>();
    }

    private void LoadLastJob()
    {
        _navigation.NavigateTo<ImportHistoryView>();
    }

    private void ViewLogs()
    {
        _navigation.NavigateTo<ImportHistoryView>();
    }
}
