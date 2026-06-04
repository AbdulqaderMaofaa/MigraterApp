using System.Windows.Input;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Domain.Entities;
using Migrix.Domain.ValueObjects;
using Migrix.Wpf.Services;
using Migrix.Wpf.Views;

namespace Migrix.Wpf.ViewModels;

public sealed class MigrationResultViewModel : ViewModelBase
{
    private readonly NavigationService _navigation;
    private readonly DialogService _dialog;
    private readonly IAssistantService _assistant;

    private MigrationResult _result = null!;
    public MigrationResult Result
    {
        get => _result;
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
        NavigationService navigation,
        DialogService dialog,
        IAssistantService assistant)
    {
        _navigation = navigation;
        _dialog = dialog;
        _assistant = assistant;

        OpenFileCommand = new RelayCommand(_ => OpenFile());
        StartNewCommand = new RelayCommand(_ => _navigation.NavigateTo<WelcomeView>());
        ViewLogsCommand = new RelayCommand(_ => ViewLogs());
        CloseCommand = new RelayCommand(_ => Close());
    }

    public async void OnResultSet()
    {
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
                _dialog.ShowError("Could not open file location.");
            }
        }
    }

    private void ViewLogs()
    {
        _navigation.NavigateTo<ImportHistoryView>();
    }

    private void Close()
    {
        System.Windows.Application.Current.Shutdown();
    }
}
