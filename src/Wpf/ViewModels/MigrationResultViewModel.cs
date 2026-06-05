using System.Collections.ObjectModel;
using System.Windows.Input;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Domain.Entities;
using Migrix.Domain.ValueObjects;
using Migrix.Wpf.Services;
namespace Migrix.Wpf.ViewModels;

public sealed class MigrationResultViewModel : ViewModelBase
{
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialog;
    private readonly IAssistantService _assistant;
    private readonly MainViewModel _mainVm;

    private MigrationResult? _result;
    public MigrationResult Result
    {
        get => _result!;
        set
        {
            SetProperty(ref _result, value);
            OnPropertyChanged(nameof(IsSuccess));
            OnPropertyChanged(nameof(SummaryText));
            OnPropertyChanged(nameof(IsBulkResult));
        }
    }

    public BulkMigrationResult? BulkResult { get; private set; }
    public ObservableCollection<BulkExportItemResult> BulkItems { get; } = [];

    public bool IsBulkResult => BulkResult != null;
    public bool IsSuccess => Result?.Success ?? false;
    public string SummaryText
    {
        get
        {
            if (BulkResult != null)
                return string.Format(
                    LocalizationService.Instance["MrBulkSummary"],
                    BulkResult.SucceededCount,
                    BulkResult.FailedCount,
                    BulkResult.OutputDirectory);

            return Result != null
                ? string.Format(
                    LocalizationService.Instance["MrSingleSummary"],
                    Result.ProcessedRecords,
                    Result.TotalRecords,
                    Result.FailedRecords,
                    Result.Duration?.ToString(@"mm\:ss") ?? "-")
                : LocalizationService.Instance["MrNoResult"];
        }
    }

    public ICommand OpenFileCommand { get; }
    public ICommand OpenFolderCommand { get; }
    public ICommand StartNewCommand { get; }
    public ICommand ViewLogsCommand { get; }
    public ICommand CloseCommand { get; }

    public MigrationRequest? LastRequest { get; set; }

    public MigrationResultViewModel(
        INavigationService navigation,
        IDialogService dialog,
        IAssistantService assistant,
        MainViewModel mainVm)
    {
        _navigation = navigation;
        _dialog = dialog;
        _assistant = assistant;
        _mainVm = mainVm;

        OpenFileCommand = new RelayCommand(_ => OpenFile());
        OpenFolderCommand = new RelayCommand(_ => OpenFolder());
        StartNewCommand = new RelayCommand(_ => _navigation.NavigateTo(AppPage.Welcome));
        ViewLogsCommand = new RelayCommand(_ => ViewLogs());
        CloseCommand = new RelayCommand(_ => Close());
    }

    public void LoadFromSession()
    {
        BulkItems.Clear();
        BulkResult = _mainVm.LastBulkResult;

        if (BulkResult != null)
        {
            foreach (var item in BulkResult.Items)
                BulkItems.Add(item);

            if (_mainVm.LastResult != null)
                Result = _mainVm.LastResult;
        }
        else if (_mainVm.LastResult != null)
        {
            Result = _mainVm.LastResult;
        }

        OnPropertyChanged(nameof(BulkResult));
        OnPropertyChanged(nameof(IsBulkResult));
        OnPropertyChanged(nameof(SummaryText));
        LastRequest = _mainVm.CurrentRequest;
    }

    public async void OnResultSet()
    {
        LoadFromSession();
        if (Result?.Success == true && LastRequest != null && !IsBulkResult)
        {
            try
            {
                var record = new ImportHistoryRecord(
                    LastRequest.JobName ?? "Migration",
                    new SourceIdentity
                    {
                        Server = LastRequest.ConnectionConfig?.Server ?? "",
                        Database = LastRequest.ConnectionConfig?.Database ?? "",
                        TableName = LastRequest.LegacyTableName ?? "",
                        ErpEntity = LastRequest.ErpEntityName,
                        TemplateId = LastRequest.TemplateId
                    },
                    LastRequest.TemplateId ?? "",
                    Result.TotalRecords,
                    Result.ProcessedRecords,
                    Result.FailedRecords,
                    true,
                    Result.StartedAt,
                    Result.CompletedAt ?? DateTime.UtcNow,
                    Result.OutputFilePath,
                    Result.FileUploaded);

                await _assistant.RecordImportAsync(record);
                await _assistant.SaveRecentTableAsync(LastRequest.LegacyTableName ?? "");
            }
            catch
            {
            }
        }
    }

    private void OpenFile()
    {
        if (!string.IsNullOrEmpty(Result?.OutputFilePath) && !IsBulkResult)
        {
            try
            {
                System.Diagnostics.Process.Start("explorer.exe",
                    $"/select,\"{Result.OutputFilePath}\"");
            }
            catch
            {
                _dialog.ShowError(LocalizationService.Instance["ErrOpenFileLocation"]);
            }
        }
    }

    private void OpenFolder()
    {
        var path = IsBulkResult ? BulkResult?.OutputDirectory : System.IO.Path.GetDirectoryName(Result?.OutputFilePath ?? "");
        if (string.IsNullOrWhiteSpace(path))
            return;

        try
        {
            System.Diagnostics.Process.Start("explorer.exe", path);
        }
        catch
        {
            _dialog.ShowError(LocalizationService.Instance["ErrOpenFileLocation"]);
        }
    }

    private void ViewLogs()
    {
        _navigation.NavigateTo(AppPage.History);
    }

    private void Close()
    {
        System.Windows.Application.Current.Shutdown();
    }
}
