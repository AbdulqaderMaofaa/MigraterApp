using System.Collections.ObjectModel;
using System.Windows.Input;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Wpf.Services;
using Migrix.Wpf.Views;

namespace Migrix.Wpf.ViewModels;

public sealed class ImportHistoryViewModel : ViewModelBase
{
    private readonly IAssistantService _assistant;
    private readonly NavigationService _navigation;
    private readonly DialogService _dialog;

    public ObservableCollection<ImportHistoryDto> HistoryRecords { get; } = [];

    private ImportHistoryDto _selectedRecord = default!;
    public ImportHistoryDto SelectedRecord
    {
        get => _selectedRecord;
        set => SetProperty(ref _selectedRecord, value);
    }

    public ICommand RefreshCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand ClearAllCommand { get; }
    public ICommand BackCommand { get; }

    public ImportHistoryViewModel(
        IAssistantService assistant,
        NavigationService navigation,
        DialogService dialog)
    {
        _assistant = assistant;
        _navigation = navigation;
        _dialog = dialog;

        RefreshCommand = new AsyncRelayCommand(async _ => await LoadHistoryAsync());
        DeleteCommand = new AsyncRelayCommand(async _ => await DeleteAsync(), _ => SelectedRecord != null);
        ClearAllCommand = new AsyncRelayCommand(async _ => await ClearAllAsync());
        BackCommand = new RelayCommand(_ => _navigation.NavigateTo<WelcomeView>());
    }

    public async Task LoadHistoryAsync()
    {
        IsBusy = true;
        try
        {
            HistoryRecords.Clear();
            var records = await _assistant.GetImportHistoryAsync();
            foreach (var r in records)
                HistoryRecords.Add(r);
            StatusMessage = $"Loaded {records.Count} history records.";
        }
        catch (Exception ex)
        {
            _dialog.ShowError($"Failed to load history: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task DeleteAsync()
    {
        if (SelectedRecord == null) return;
        var confirmed = _dialog.ShowConfirm($"Delete history record for '{SelectedRecord.TableName}'?");
        if (!confirmed) return;

        try
        {
            await _assistant.DeleteImportAsync(SelectedRecord.Id);
            HistoryRecords.Remove(SelectedRecord);
            StatusMessage = $"Deleted record for {SelectedRecord.TableName}.";
        }
        catch (Exception ex)
        {
            _dialog.ShowError($"Failed to delete: {ex.Message}");
        }
    }

    private async Task ClearAllAsync()
    {
        var confirmed = _dialog.ShowConfirm("Clear all import history?");
        if (!confirmed) return;

        try
        {
            await _assistant.ClearImportHistoryAsync();
            HistoryRecords.Clear();
            StatusMessage = "All history cleared.";
        }
        catch (Exception ex)
        {
            _dialog.ShowError($"Failed to clear: {ex.Message}");
        }
    }
}
