using System.Collections.ObjectModel;
using System.Data;
using System.Windows.Input;
using Migrix.Application.Interfaces;
using Migrix.Wpf.Services;
using Migrix.Wpf.Views;

namespace Migrix.Wpf.ViewModels;

public sealed class DataPreviewViewModel : ViewModelBase
{
    private readonly IDataExtractor _extractor;
    private readonly IMigrationLogger _logger;
    private readonly NavigationService _navigation;
    private readonly DialogService _dialog;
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

    public ICommand RefreshPreviewCommand { get; }
    public ICommand NextCommand { get; }
    public ICommand BackCommand { get; }

    public DataPreviewViewModel(
        IDataExtractor extractor,
        IMigrationLogger logger,
        NavigationService navigation,
        DialogService dialog,
        MainViewModel mainVm)
    {
        _extractor = extractor;
        _logger = logger;
        _navigation = navigation;
        _dialog = dialog;
        _mainVm = mainVm;

        RefreshPreviewCommand = new AsyncRelayCommand(async _ => await LoadPreviewAsync());
        NextCommand = new RelayCommand(_ => _navigation.NavigateTo<MappingConfigView>());
        BackCommand = new RelayCommand(_ => _navigation.NavigateTo<DataSourceConfigView>());
    }

    public async Task LoadPreviewAsync()
    {
        var config = _mainVm.CurrentRequest.ConnectionConfig;
        var tableName = _mainVm.CurrentRequest.LegacyTableName;
        if (config == null || string.IsNullOrWhiteSpace(tableName))
        {
            _dialog.ShowWarning("No table selected. Please go back and select a table.");
            return;
        }

        IsBusy = true;
        StatusMessage = LocalizationService.Instance["LoadingPreview"];

        try
        {
            TableName = tableName;

            var totalCount = await _extractor.GetRecordCountAsync(config, tableName);
            TotalRowCount = totalCount;

            var data = await _extractor.ExtractDataAsync(config, tableName, maxRecords: 20);
            TotalRecords = data.Count;

            var table = new DataTable();
            if (data.Count > 0)
            {
                foreach (var key in data[0].Keys)
                    table.Columns.Add(key, typeof(string));

                foreach (var record in data)
                {
                    var row = table.NewRow();
                    foreach (var kv in record)
                        row[kv.Key] = kv.Value?.ToString() ?? "";
                    table.Rows.Add(row);
                }
            }

            PreviewTable = table;

            var msg = string.Format(LocalizationService.Instance["PreviewLoaded"], data.Count);
            StatusMessage = $"{msg} (Total: {totalCount})";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
            _dialog.ShowError($"Preview failed: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }
}