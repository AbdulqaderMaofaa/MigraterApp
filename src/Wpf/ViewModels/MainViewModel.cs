using System.Windows.Input;
using Migrix.Application.DTOs;
using Migrix.Wpf.Services;
using Migrix.Wpf.Views;

namespace Migrix.Wpf.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private readonly NavigationService _navigation;
    private readonly DialogService _dialog;

    public MigrationRequest CurrentRequest { get; set; } = new()
    {
        JobName = "New Migration",
        ErpEntityName = "Customers"
    };

    public MigrationResult LastResult { get; set; } = null!;
    public ViewModelBase CurrentPageViewModel { get; private set; } = null!;

    private string _statusMessage = "جاهز";
    public new string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    private string _currentPageName = "Welcome";
    public string CurrentPageName
    {
        get => _currentPageName;
        set => SetProperty(ref _currentPageName, value);
    }

    public int TotalSteps => 7;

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
        ? $"الخطوة {CurrentStep} من {TotalSteps}"
        : "";

    public string[] StepNames =>
    [
        LocalizationService.Instance["StepConnection"],
        LocalizationService.Instance["StepPreview"],
        LocalizationService.Instance["StepMapping"],
        LocalizationService.Instance["StepTemplate"],
        LocalizationService.Instance["StepExport"],
        LocalizationService.Instance["StepMigration"],
        LocalizationService.Instance["StepResult"],
    ];

    public ICommand GoToWelcomeCommand { get; }
    public ICommand GoToDataSourceCommand { get; }
    public ICommand GoToPreviewCommand { get; }
    public ICommand GoToMappingCommand { get; }
    public ICommand GoToTemplatesCommand { get; }
    public ICommand GoToExportCommand { get; }
    public ICommand GoToProgressCommand { get; }
    public ICommand GoToResultCommand { get; }
    public ICommand GoToHistoryCommand { get; }
    public ICommand GoToStorageCommand { get; }

    public MainViewModel(NavigationService navigation, DialogService dialog)
    {
        _navigation = navigation;
        _dialog = dialog;

        GoToWelcomeCommand = new RelayCommand(_ => NavigateTo<WelcomeView>());
        GoToDataSourceCommand = new RelayCommand(_ => NavigateTo<DataSourceConfigView>());
        GoToPreviewCommand = new RelayCommand(_ => NavigateTo<DataPreviewView>());
        GoToMappingCommand = new RelayCommand(_ => NavigateTo<MappingConfigView>());
        GoToTemplatesCommand = new RelayCommand(_ => NavigateTo<TemplateSelectionView>());
        GoToExportCommand = new RelayCommand(_ => NavigateTo<ExportOptionsView>());
        GoToProgressCommand = new RelayCommand(_ => NavigateTo<MigrationProgressView>());
        GoToResultCommand = new RelayCommand(_ => NavigateTo<MigrationResultView>());
        GoToHistoryCommand = new RelayCommand(_ => NavigateTo<ImportHistoryView>());
        GoToStorageCommand = new RelayCommand(_ => NavigateTo<StorageSettingsView>());
    }

    public void NavigateTo<TView>() where TView : System.Windows.Controls.UserControl
    {
        _navigation.NavigateTo<TView>();
        CurrentPageName = typeof(TView).Name.Replace("View", "");
        CurrentStep = typeof(TView).Name switch
        {
            nameof(WelcomeView) => 0,
            nameof(DataSourceConfigView) => 1,
            nameof(DataPreviewView) => 2,
            nameof(MappingConfigView) => 3,
            nameof(TemplateSelectionView) => 4,
            nameof(ExportOptionsView) => 5,
            nameof(MigrationProgressView) => 6,
            nameof(MigrationResultView) => 7,
            _ => 0
        };
    }
}
