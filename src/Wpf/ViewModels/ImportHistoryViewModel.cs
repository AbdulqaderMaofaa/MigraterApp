using System.Collections.ObjectModel;
using System.Windows.Input;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Wpf.Services;
namespace Migrix.Wpf.ViewModels;

public sealed class ImportHistoryViewModel : ViewModelBase
{
    private readonly IAssistantService _assistant;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialog;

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
        INavigationService navigation,
        IDialogService dialog)
    {
        _assistant = assistant;
        _navigation = navigation;
        _dialog = dialog;

        RefreshCommand = new AsyncRelayCommand(async _ => await LoadHistoryAsync());
        DeleteCommand = new AsyncRelayCommand(async _ => await DeleteAsync(), _ => SelectedRecord != null);
        ClearAllCommand = new AsyncRelayCommand(async _ => await ClearAllAsync());
        BackCommand = new RelayCommand(_ => _navigation.NavigateTo(AppPage.Welcome));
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
            StatusMessage = string.Format(LocalizationService.Instance["MsgHistoryLoaded"], records.Count);
        }
        catch (Exception ex)
        {
            _dialog.ShowError(string.Format(LocalizationService.Instance["ErrLoadHistoryFailed"], ex.Message));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task DeleteAsync()
    {
        if (SelectedRecord == null) return;
        var confirmed = _dialog.ShowConfirm(
            string.Format(LocalizationService.Instance["ConfirmDeleteHistory"], SelectedRecord.TableName));
        if (!confirmed) return;

        try
        {
            await _assistant.DeleteImportAsync(SelectedRecord.Id);
            HistoryRecords.Remove(SelectedRecord);
            StatusMessage = string.Format(LocalizationService.Instance["MsgHistoryDeleted"], SelectedRecord.TableName);
        }
        catch (Exception ex)
        {
            _dialog.ShowError(string.Format(LocalizationService.Instance["ErrDeleteHistoryFailed"], ex.Message));
        }
    }

    private async Task ClearAllAsync()
    {
        var confirmed = _dialog.ShowConfirm(LocalizationService.Instance["ConfirmClearHistory"]);
        if (!confirmed) return;

        try
        {
            await _assistant.ClearImportHistoryAsync();
            HistoryRecords.Clear();
            StatusMessage = LocalizationService.Instance["MsgHistoryCleared"];
        }
        catch (Exception ex)
        {
            _dialog.ShowError(string.Format(LocalizationService.Instance["ErrClearHistoryFailed"], ex.Message));
        }
    }
}
