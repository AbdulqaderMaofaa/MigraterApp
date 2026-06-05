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
        }
    }

    public bool IsSuccess => Result?.Success ?? false;
    public string SummaryText => Result != null
        ? $"Processed: {Result.ProcessedRecords} / {Result.TotalRecords} | " +
          $"Failed: {Result.FailedRecords} | Duration: {Result.Duration?.ToString(@"mm\:ss")}"
        : "No result available.";

    public ICommand OpenFileCommand { get; }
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
        StartNewCommand = new RelayCommand(_ => _navigation.NavigateTo(AppPage.Welcome));
        ViewLogsCommand = new RelayCommand(_ => ViewLogs());
        CloseCommand = new RelayCommand(_ => Close());
    }

    public void LoadFromSession()
    {
        if (_mainVm.LastResult != null)
            Result = _mainVm.LastResult;
        LastRequest = _mainVm.CurrentRequest;
    }

    public async void OnResultSet()
    {
        LoadFromSession();
        if (Result?.Success == true && LastRequest != null)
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
                if (LastRequest.TemplateId != null)
                    await _assistant.SaveRecentTemplateAsync(LastRequest.TemplateId);
            }
            catch
            {
            }
        }
    }

    private void OpenFile()
    {
        if (!string.IsNullOrEmpty(Result?.OutputFilePath))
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

    private void ViewLogs()
    {
        _navigation.NavigateTo(AppPage.History);
    }

    private void Close()
    {
        System.Windows.Application.Current.Shutdown();
    }
}
