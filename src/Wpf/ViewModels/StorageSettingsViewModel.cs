using System.Windows.Input;
using Migrix.Application.Interfaces;
using Migrix.Wpf.Services;
namespace Migrix.Wpf.ViewModels;

public sealed class StorageSettingsViewModel : ViewModelBase
{
    private readonly IStorageService _storage;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialog;

    public string CurrentLocation => _storage.BasePath;
    public bool IsDefaultLocation => _storage.IsDefaultLocation;
    public string LocationType => _storage.IsDefaultLocation ? "Default Location" : "Custom Location";

    private string _customPath = string.Empty;
    public string CustomPath
    {
        get => _customPath;
        set => SetProperty(ref _customPath, value);
    }

    private string _storageSummary = string.Empty;
    public string StorageSummary
    {
        get => _storageSummary;
        set => SetProperty(ref _storageSummary, value);
    }

    private string _statusMessage = string.Empty;
    public new string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public ICommand OpenFolderCommand { get; }
    public ICommand BrowseCommand { get; }
    public ICommand ApplyCustomPathCommand { get; }
    public ICommand ResetToDefaultCommand { get; }
    public ICommand CreateBackupCommand { get; }
    public ICommand RestoreBackupCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand BackCommand { get; }

    public StorageSettingsViewModel(
        IStorageService storage,
        INavigationService navigation,
        IDialogService dialog)
    {
        _storage = storage;
        _navigation = navigation;
        _dialog = dialog;

        OpenFolderCommand = new RelayCommand(_ => OpenFolder());
        BrowseCommand = new RelayCommand(_ => Browse());
        ApplyCustomPathCommand = new AsyncRelayCommand(async _ => await ApplyCustomPathAsync());
        ResetToDefaultCommand = new AsyncRelayCommand(async _ => await ResetToDefaultAsync());
        CreateBackupCommand = new AsyncRelayCommand(async _ => await CreateBackupAsync());
        RestoreBackupCommand = new AsyncRelayCommand(async _ => await RestoreBackupAsync());
        RefreshCommand = new AsyncRelayCommand(async _ => await RefreshAsync());
        BackCommand = new RelayCommand(_ => NavigateBack());
    }

    public async Task LoadAsync()
    {
        await RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        IsBusy = true;
        try
        {
            CustomPath = _storage.BasePath;
            StorageSummary = await _storage.GetStorageSummaryAsync();
            OnPropertyChanged(nameof(CurrentLocation));
            OnPropertyChanged(nameof(IsDefaultLocation));
            OnPropertyChanged(nameof(LocationType));
            StatusMessage = LocalizationService.Instance["MsgStorageRefreshed"];
        }
        catch (Exception ex)
        {
            StatusMessage = string.Format(LocalizationService.Instance["ErrGeneric"], ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void OpenFolder()
    {
        _storage.OpenInExplorerAsync();
    }

    private void Browse()
    {
        var path = _dialog.ShowFolderBrowserDialog();
        if (path != null)
            CustomPath = path;
    }

    private async Task ApplyCustomPathAsync()
    {
        if (string.IsNullOrWhiteSpace(CustomPath))
        {
            _dialog.ShowWarning(LocalizationService.Instance["WarnEnterValidPath"]);
            return;
        }

        if (CustomPath.Equals(_storage.BasePath, StringComparison.OrdinalIgnoreCase))
        {
            StatusMessage = LocalizationService.Instance["MsgAlreadyUsingLocation"];
            return;
        }

        try
        {
            IsBusy = true;
            StatusMessage = LocalizationService.Instance["MsgMigratingData"];
            await _storage.ChangeLocationAsync(CustomPath);
            await RefreshAsync();
            _dialog.ShowInfo(LocalizationService.Instance["InfoStorageChanged"]);
        }
        catch (UnauthorizedAccessException)
        {
            _dialog.ShowError(LocalizationService.Instance["ErrStorageWritePermission"]);
        }
        catch (Exception ex)
        {
            _dialog.ShowError(string.Format(LocalizationService.Instance["ErrChangeLocationFailed"], ex.Message));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ResetToDefaultAsync()
    {
        if (_storage.IsDefaultLocation)
        {
            _dialog.ShowInfo(LocalizationService.Instance["InfoAlreadyDefaultLocation"]);
            return;
        }

        var confirmed = _dialog.ShowConfirm(LocalizationService.Instance["ConfirmResetStorage"]);
        if (!confirmed) return;

        try
        {
            IsBusy = true;
            StatusMessage = LocalizationService.Instance["MsgResettingDefault"];
            await _storage.ResetToDefaultAsync();
            await RefreshAsync();
            _dialog.ShowInfo(LocalizationService.Instance["InfoStorageReset"]);
        }
        catch (Exception ex)
        {
            _dialog.ShowError(string.Format(LocalizationService.Instance["ErrResetFailed"], ex.Message));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task CreateBackupAsync()
    {
        var path = _dialog.ShowSaveFileDialog("Migrix_Backup.zip", "ZIP Files (*.zip)|*.zip");
        if (path == null) return;

        try
        {
            IsBusy = true;
            StatusMessage = LocalizationService.Instance["MsgCreatingBackup"];
            await _storage.CreateBackupAsync(path);
            _dialog.ShowInfo(string.Format(LocalizationService.Instance["InfoBackupCreated"], path));
        }
        catch (Exception ex)
        {
            _dialog.ShowError(string.Format(LocalizationService.Instance["ErrBackupFailed"], ex.Message));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task RestoreBackupAsync()
    {
        var path = _dialog.ShowOpenFileDialog("ZIP Files (*.zip)|*.zip");
        if (path == null) return;

        var confirmed = _dialog.ShowConfirm(LocalizationService.Instance["ConfirmRestoreBackup"]);
        if (!confirmed) return;

        try
        {
            IsBusy = true;
            StatusMessage = LocalizationService.Instance["MsgRestoringBackup"];
            await _storage.RestoreBackupAsync(path);
            await RefreshAsync();
            _dialog.ShowInfo(LocalizationService.Instance["InfoBackupRestored"]);
        }
        catch (Exception ex)
        {
            _dialog.ShowError(string.Format(LocalizationService.Instance["ErrRestoreFailed"], ex.Message));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void NavigateBack()
    {
        _navigation.NavigateTo(AppPage.Welcome);
    }
}
