using System.Collections.ObjectModel;
using System.Windows.Input;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Application.Services;
using Migrix.Wpf.Services;

namespace Migrix.Wpf.ViewModels;

public sealed class WelcomeViewModel : ViewModelBase
{
    private readonly INavigationService _navigation;
    private readonly IAssistantService _assistant;
    private readonly IMigrationJobRepository _jobRepository;
    private readonly IDialogService _dialog;
    private readonly MainViewModel _mainVm;

    public ObservableCollection<RecentActivityItem> RecentActivities { get; } = [];

    private bool _hasRecentActivities;
    public bool HasRecentActivities
    {
        get => _hasRecentActivities;
        set => SetProperty(ref _hasRecentActivities, value);
    }

    public ICommand StartNewMigrationCommand { get; }
    public ICommand LoadLastJobCommand { get; }
    public ICommand ViewLogsCommand { get; }
    public ICommand GoToStorageCommand { get; }
    public ICommand NavigateToHistoryCommand { get; }

    public WelcomeViewModel(
        INavigationService navigation,
        IAssistantService assistant,
        IMigrationJobRepository jobRepository,
        IDialogService dialog,
        MainViewModel mainVm)
    {
        _navigation = navigation;
        _assistant = assistant;
        _jobRepository = jobRepository;
        _dialog = dialog;
        _mainVm = mainVm;

        StartNewMigrationCommand = new RelayCommand(_ => StartNewMigration());
        LoadLastJobCommand = new AsyncRelayCommand(async _ => await LoadLastJobAsync());
        ViewLogsCommand = new RelayCommand(_ => _navigation.NavigateTo(AppPage.History));
        GoToStorageCommand = new RelayCommand(_ => _navigation.NavigateTo(AppPage.Storage));
        NavigateToHistoryCommand = new RelayCommand(_ => _navigation.NavigateTo(AppPage.History));
    }

    public async Task LoadRecentAsync()
    {
        try
        {
            var history = await _assistant.GetImportHistoryAsync();
            RecentActivities.Clear();
            foreach (var item in history.Take(5))
            {
                RecentActivities.Add(new RecentActivityItem
                {
                    TableName = item.TableName,
                    CompletedAt = item.CompletedAt,
                    Success = item.Success,
                    RecordsLabel = string.Format(
                        LocalizationService.Instance["WelcomeRecordsCount"],
                        item.ProcessedRecords),
                    StatusLabel = item.Success
                        ? LocalizationService.Instance["StatusCompleted"]
                        : LocalizationService.Instance["StatusFailed"]
                });
            }
            HasRecentActivities = RecentActivities.Count > 0;
        }
        catch (Exception ex)
        {
            HasRecentActivities = false;
            StatusMessage = ex.Message;
        }
    }

    private void StartNewMigration()
    {
        _mainVm.CurrentJobId = null;
        _navigation.NavigateTo(AppPage.DataSource);
    }

    private async Task LoadLastJobAsync()
    {
        var job = await _jobRepository.GetLatestResumableAsync();
        if (job == null)
        {
            _dialog.ShowInfo(LocalizationService.Instance["NoResumableJob"]);
            return;
        }

        _mainVm.CurrentRequest = MigrationJobMapper.ToRequest(job);
        _mainVm.CurrentJobId = job.Id;

        var page = job.LastWizardStep switch
        {
            AppWizardStep.DataPreview => AppPage.DataPreview,
            AppWizardStep.Mapping => AppPage.Mapping,
            AppWizardStep.Template => AppPage.Export,
            AppWizardStep.Export => AppPage.Export,
            AppWizardStep.Progress => AppPage.Export,
            _ => AppPage.DataSource
        };

        _navigation.NavigateTo(page);
        StatusMessage = LocalizationService.Instance["JobResumed"];
    }
}
