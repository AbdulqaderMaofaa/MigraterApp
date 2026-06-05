using System.Collections.ObjectModel;
using System.Windows.Input;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Domain.Enums;
using Migrix.Wpf.Services;
namespace Migrix.Wpf.ViewModels;

public sealed class ExportOptionsViewModel : ViewModelBase
{
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialog;
    private readonly MainViewModel _mainVm;
    private readonly IAppSettingsService _settings;
    private readonly IMigrationSourceRegistry _sourceRegistry;

    private ExportMode _selectedMode = ExportMode.LocalFile;
    public ExportMode SelectedMode
    {
        get => _selectedMode;
        set
        {
            if (!SetProperty(ref _selectedMode, value)) return;
            _isLocalExport = value == ExportMode.LocalFile;
            OnPropertyChanged(nameof(IsLocalExport));
        }
    }

    private bool _isLocalExport = true;
    public bool IsLocalExport
    {
        get => _isLocalExport;
        set
        {
            if (!SetProperty(ref _isLocalExport, value) || !value) return;
            SelectedMode = ExportMode.LocalFile;
        }
    }

    public bool IsBulkMode => _mainVm.CurrentRequest.ExportScope == ExportScope.AllEntities;

    private bool _includeOptionalSources;
    public bool IncludeOptionalSources
    {
        get => _includeOptionalSources;
        set => SetProperty(ref _includeOptionalSources, value);
    }

    private string _outputDirectory = string.Empty;
    public string OutputDirectory
    {
        get => _outputDirectory;
        set => SetProperty(ref _outputDirectory, value);
    }

    public ObservableCollection<BulkSourceSelectionItem> BulkSources { get; } = [];

    public ICommand BrowseOutputCommand { get; }
    public ICommand StartMigrationCommand { get; }
    public ICommand BackCommand { get; }

    public ExportOptionsViewModel(
        INavigationService navigation,
        IDialogService dialog,
        MainViewModel mainVm,
        IAppSettingsService settings,
        IMigrationSourceRegistry sourceRegistry)
    {
        _navigation = navigation;
        _dialog = dialog;
        _mainVm = mainVm;
        _settings = settings;
        _sourceRegistry = sourceRegistry;

        BrowseOutputCommand = new RelayCommand(_ => BrowseOutput());
        StartMigrationCommand = new AsyncRelayCommand(async _ => await StartMigrationAsync());
        BackCommand = new RelayCommand(_ => _navigation.NavigateTo(
            IsBulkMode ? AppPage.DataSource : AppPage.Mapping));

        RestoreSettings();
    }

    public void OnNavigatedTo()
    {
        OnPropertyChanged(nameof(IsBulkMode));
        RestoreSettings();
        LoadBulkSources();
    }

    private void LoadBulkSources()
    {
        BulkSources.Clear();
        foreach (var source in _sourceRegistry.GetAllSources().OrderBy(s => s.ExportOrder))
        {
            BulkSources.Add(new BulkSourceSelectionItem
            {
                SourceId = source.SourceId,
                ProfileName = source.ProfileName,
                ViewName = source.ViewName,
                IsOptional = source.IsOptional,
                IsSelected = !source.IsOptional
            });
        }
    }

    private void RestoreSettings()
    {
        var s = _settings.Current;
        _selectedMode = ExportMode.LocalFile;
        OnPropertyChanged(nameof(IsLocalExport));

        if (!string.IsNullOrWhiteSpace(s.LastOutputDirectory))
            _outputDirectory = s.LastOutputDirectory;
    }

    private void BrowseOutput()
    {
        var path = _dialog.ShowSaveFileDialog("Migration_Output.xlsx");
        if (path != null)
            OutputDirectory = System.IO.Path.GetDirectoryName(path) ?? string.Empty;
    }

    private async Task StartMigrationAsync()
    {
        if (string.IsNullOrWhiteSpace(OutputDirectory))
        {
            _dialog.ShowWarning(LocalizationService.Instance["OutputDirectoryRequired"]);
            return;
        }

        var request = _mainVm.CurrentRequest;
        request.ExportMode = ExportMode.LocalFile;
        request.OutputDirectory = OutputDirectory;
        request.IncludeOptionalSources = IncludeOptionalSources;

        if (request.ExportScope == ExportScope.AllEntities)
        {
            request.BulkSourceIds = BulkSources
                .Where(s => s.IsSelected)
                .Select(s => s.SourceId)
                .ToList();
        }

        var s = _settings.Current;
        s.LastExportMode = ExportMode.LocalFile;
        s.LastOutputDirectory = OutputDirectory;
        _ = _settings.SaveAsync();

        _mainVm.LastResult = null;
        _mainVm.LastBulkResult = null;
        _mainVm.ShouldStartMigration = true;
        await _mainVm.SaveDraftAsync(AppWizardStep.Progress);
        _navigation.NavigateTo(AppPage.Progress);
    }
}

public sealed class BulkSourceSelectionItem : ViewModelBase
{
    public string SourceId { get; init; } = string.Empty;
    public string ProfileName { get; init; } = string.Empty;
    public string ViewName { get; init; } = string.Empty;
    public bool IsOptional { get; init; }

    private bool _isSelected = true;
    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public string DisplayName => IsOptional
        ? $"{ProfileName} ({ViewName}){LocalizationService.Instance["BulkSourceOptionalSuffix"]}"
        : $"{ProfileName} ({ViewName})";
}
