using System.Windows.Input;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Application.Services;
using Migrix.Wpf.Services;

namespace Migrix.Wpf.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private readonly INavigationService _navigation;
    private readonly IMigrationJobRepository _jobRepository;

    public MigrationRequest CurrentRequest { get; set; } = new()
    {
        JobName = "New Migration",
        ErpEntityName = "Customers"
    };

    public Guid? CurrentJobId { get; set; }
    public MigrationResult? LastResult { get; set; }
    public BulkMigrationResult? LastBulkResult { get; set; }
    public bool ShouldStartMigration { get; set; }

    private string _statusMessage = "";
    public new string StatusMessage
    {
        get => string.IsNullOrEmpty(_statusMessage)
            ? LocalizationService.Instance["StatusReady"]
            : _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    private string _currentPageName = "Welcome";
    public string CurrentPageName
    {
        get => _currentPageName;
        set => SetProperty(ref _currentPageName, value);
    }

    public int TotalSteps => 6;

    private int _currentStep;
    public int CurrentStep
    {
        get => _currentStep;
        set
        {
            if (SetProperty(ref _currentStep, value))
                OnPropertyChanged(nameof(StepLabel));
        }
    }

    public string StepLabel => CurrentStep > 0 && CurrentStep <= TotalSteps
        ? string.Format(LocalizationService.Instance["StepProgress"], CurrentStep, TotalSteps)
        : "";

    public string[] StepNames =>
    [
        LocalizationService.Instance["StepConnection"],
        LocalizationService.Instance["StepPreview"],
        LocalizationService.Instance["StepMapping"],
        LocalizationService.Instance["StepExport"],
        LocalizationService.Instance["StepMigration"],
        LocalizationService.Instance["StepResult"],
    ];

    public ICommand GoToWelcomeCommand { get; }
    public ICommand GoToDataSourceCommand { get; }
    public ICommand GoToPreviewCommand { get; }
    public ICommand GoToMappingCommand { get; }
    public ICommand GoToExportCommand { get; }
    public ICommand GoToProgressCommand { get; }
    public ICommand GoToResultCommand { get; }
    public ICommand GoToHistoryCommand { get; }
    public ICommand GoToStorageCommand { get; }

    public MainViewModel(INavigationService navigation, IMigrationJobRepository jobRepository)
    {
        _navigation = navigation;
        _jobRepository = jobRepository;

        GoToWelcomeCommand = new RelayCommand(_ => NavigateTo(AppPage.Welcome));
        GoToDataSourceCommand = new RelayCommand(_ => NavigateTo(AppPage.DataSource));
        GoToPreviewCommand = new RelayCommand(_ => NavigateTo(AppPage.DataPreview));
        GoToMappingCommand = new RelayCommand(_ => NavigateTo(AppPage.Mapping));
        GoToExportCommand = new RelayCommand(_ => NavigateTo(AppPage.Export));
        GoToProgressCommand = new RelayCommand(_ => NavigateTo(AppPage.Progress));
        GoToResultCommand = new RelayCommand(_ => NavigateTo(AppPage.Result));
        GoToHistoryCommand = new RelayCommand(_ => NavigateTo(AppPage.History));
        GoToStorageCommand = new RelayCommand(_ => NavigateTo(AppPage.Storage));

        _navigation.NavigationChanged += OnNavigationChanged;
    }

    private void OnNavigationChanged(AppPage page) => UpdatePageState(page);

    public void UpdatePageState(AppPage page)
    {
        CurrentPageName = GetLocalizedPageName(page);
        CurrentStep = page switch
        {
            AppPage.Welcome => 0,
            AppPage.DataSource => 1,
            AppPage.DataPreview => 2,
            AppPage.Mapping => 3,
            AppPage.Export => 4,
            AppPage.Progress => 5,
            AppPage.Result => 6,
            _ => 0
        };
    }

    private static string GetLocalizedPageName(AppPage page) => page switch
    {
        AppPage.Welcome => LocalizationService.Instance["PageWelcome"],
        AppPage.DataSource => LocalizationService.Instance["PageDataSource"],
        AppPage.DataPreview => LocalizationService.Instance["PageDataPreview"],
        AppPage.Mapping => LocalizationService.Instance["PageMapping"],
        AppPage.Export => LocalizationService.Instance["PageExport"],
        AppPage.Progress => LocalizationService.Instance["PageProgress"],
        AppPage.Result => LocalizationService.Instance["PageResult"],
        AppPage.History => LocalizationService.Instance["PageHistory"],
        AppPage.Storage => LocalizationService.Instance["PageStorage"],
        AppPage.Settings => LocalizationService.Instance["PageSettings"],
        _ => page.ToString()
    };

    public async Task SaveDraftAsync(AppWizardStep step)
    {
        MigrationJobState state;
        if (CurrentJobId.HasValue)
        {
            state = await _jobRepository.GetByIdAsync(CurrentJobId.Value);
            state.Request = CurrentRequest;
            state.LastWizardStep = step;
        }
        else
        {
            state = MigrationJobMapper.FromRequest(CurrentRequest, step);
            CurrentJobId = state.Id;
        }

        await _jobRepository.SaveAsync(state);
    }

    public void NavigateTo(AppPage page) => _navigation.NavigateTo(page);
}
