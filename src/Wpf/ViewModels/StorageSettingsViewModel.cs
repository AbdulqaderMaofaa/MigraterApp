using System.Windows.Input;
using Migrix.Application.Interfaces;
using Migrix.Wpf.Services;
using Migrix.Wpf.Views;

namespace Migrix.Wpf.ViewModels;

public sealed class StorageSettingsViewModel : ViewModelBase
{
    private readonly IStorageService _storage;
    private readonly NavigationService _navigation;
    private readonly DialogService _dialog;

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
        NavigationService navigation,
        DialogService dialog)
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
            StatusMessage = "Storage information refreshed.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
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
            _dialog.ShowWarning("Please enter a valid path.");
            return;
        }

        if (CustomPath.Equals(_storage.BasePath, StringComparison.OrdinalIgnoreCase))
        {
            StatusMessage = "Already using this location.";
            return;
        }

        try
        {
            IsBusy = true;
            StatusMessage = "Migrating data to new location...";
            await _storage.ChangeLocationAsync(CustomPath);
            await RefreshAsync();
            _dialog.ShowInfo("Storage location changed successfully.\nAll data has been migrated.");
        }
        catch (UnauthorizedAccessException)
        {
            _dialog.ShowError("Cannot write to the selected location. Check permissions.");
        }
        catch (Exception ex)
        {
            _dialog.ShowError($"Failed to change location: {ex.Message}");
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
            _dialog.ShowInfo("Already using the default location.");
            return;
        }

        var confirmed = _dialog.ShowConfirm(
            "Reset storage to default location?\nAll data will be migrated.");
        if (!confirmed) return;

        try
        {
            IsBusy = true;
            StatusMessage = "Resetting to default location...";
            await _storage.ResetToDefaultAsync();
            await RefreshAsync();
            _dialog.ShowInfo("Storage has been reset to default location.");
        }
        catch (Exception ex)
        {
            _dialog.ShowError($"Failed to reset: {ex.Message}");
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
            StatusMessage = "Creating backup...";
            await _storage.CreateBackupAsync(path);
            _dialog.ShowInfo($"Backup created successfully:\n{path}");
        }
        catch (Exception ex)
        {
            _dialog.ShowError($"Backup failed: {ex.Message}");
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

        var confirmed = _dialog.ShowConfirm(
            "Restore backup?\nCurrent data will be replaced.");
        if (!confirmed) return;

        try
        {
            IsBusy = true;
            StatusMessage = "Restoring backup...";
            await _storage.RestoreBackupAsync(path);
            await RefreshAsync();
            _dialog.ShowInfo("Backup restored successfully.");
        }
        catch (Exception ex)
        {
            _dialog.ShowError($"Restore failed: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void NavigateBack()
    {
        _navigation.NavigateTo<WelcomeView>();
    }
}
