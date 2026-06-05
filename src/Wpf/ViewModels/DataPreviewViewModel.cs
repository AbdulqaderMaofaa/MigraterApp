using System.Data;
using System.Windows.Input;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Domain.Enums;
using Migrix.Shared.Helpers;
using Migrix.Wpf.Services;

namespace Migrix.Wpf.ViewModels;

public sealed class DataPreviewViewModel : ViewModelBase
{
    private readonly IMigrationEngine _engine;
    private readonly IDataExtractor _extractor;
    private readonly IMigrationSourceRegistry _sourceRegistry;
    private readonly IMigrationLogger _logger;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialog;
    private readonly MainViewModel _mainVm;

    private DataTable _previewTable = new();
    public DataTable PreviewTable
    {
        get => _previewTable;
        set => SetProperty(ref _previewTable, value);
    }

    private int _totalRecords;
    public int TotalRecords
    {
        get => _totalRecords;
        set => SetProperty(ref _totalRecords, value);
    }

    private long _totalRowCount;
    public long TotalRowCount
    {
        get => _totalRowCount;
        set => SetProperty(ref _totalRowCount, value);
    }

    private string _tableName = string.Empty;
    public string TableName
    {
        get => _tableName;
        set => SetProperty(ref _tableName, value);
    }

    public string TotalRowCountText =>
        string.Format(LocalizationService.Instance["DpTotalRecords"], TotalRowCount);

    public string SampleRowsText =>
        string.Format(LocalizationService.Instance["DpSampleRows"], TotalRecords);

    public bool HasPreviewData => PreviewTable.Rows.Count > 0;

    public ICommand RefreshPreviewCommand { get; }
    public ICommand NextCommand { get; }
    public ICommand BackCommand { get; }

    public DataPreviewViewModel(
        IMigrationEngine engine,
        IDataExtractor extractor,
        IMigrationSourceRegistry sourceRegistry,
        IMigrationLogger logger,
        INavigationService navigation,
        IDialogService dialog,
        MainViewModel mainVm)
    {
        _engine = engine;
        _extractor = extractor;
        _sourceRegistry = sourceRegistry;
        _logger = logger;
        _navigation = navigation;
        _dialog = dialog;
        _mainVm = mainVm;

        RefreshPreviewCommand = new AsyncRelayCommand(async _ => await LoadPreviewAsync());
        NextCommand = new AsyncRelayCommand(async _ => await GoToMappingAsync());
        BackCommand = new RelayCommand(_ => _navigation.NavigateTo(AppPage.DataSource));
    }

    public async Task LoadPreviewAsync()
    {
        var config = _mainVm.CurrentRequest.ConnectionConfig;
        var tableName = _mainVm.CurrentRequest.LegacyTableName;
        if (config == null || string.IsNullOrWhiteSpace(tableName))
        {
            _dialog.ShowWarning(LocalizationService.Instance["NoTableSelected"]);
            return;
        }

        IsBusy = true;
        StatusMessage = LocalizationService.Instance["LoadingPreview"];

        try
        {
            TableName = tableName;
            var sourceQuery = _sourceRegistry.GetByViewName(tableName)?.SourceQuery;
            TotalRowCount = await _extractor.GetRecordCountAsync(config, tableName, sourceQuery);

            var previewResult = await _engine.PreviewMigrationAsync(_mainVm.CurrentRequest);
            if (previewResult.Status == MigrationStatus.Failed)
            {
                _dialog.ShowError(previewResult.ErrorMessage ?? LocalizationService.Instance["PreviewFailed"]);
                return;
            }

            var data = await _extractor.ExtractDataAsync(config, tableName, maxRecords: 20, sourceQuery: sourceQuery);
            TotalRecords = data.Count;
            PreviewTable = DataTableHelper.ToDataTable(data);
            OnPropertyChanged(nameof(HasPreviewData));
            OnPropertyChanged(nameof(TotalRowCountText));
            OnPropertyChanged(nameof(SampleRowsText));

            StatusMessage = string.Format(
                LocalizationService.Instance["PreviewLoaded"],
                data.Count,
                TotalRowCount);
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            _dialog.ShowError($"{LocalizationService.Instance["PreviewFailed"]}: {ex.Message}");
            _logger.LogError($"Preview failed: {ex.Message}", nameof(DataPreviewViewModel), ex.ToString());
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task GoToMappingAsync()
    {
        await _mainVm.SaveDraftAsync(AppWizardStep.Mapping);
        _navigation.NavigateTo(AppPage.Mapping);
    }
}
