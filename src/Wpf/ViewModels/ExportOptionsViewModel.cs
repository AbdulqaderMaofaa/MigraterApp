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
    private readonly IErpAuthService _erpAuth;
    private readonly IApiUploadService _apiUpload;

    private ExportMode _selectedMode = ExportMode.LocalFile;
    public ExportMode SelectedMode
    {
        get => _selectedMode;
        set
        {
            if (!SetProperty(ref _selectedMode, value)) return;
            _isLocalExport = value == ExportMode.LocalFile;
            _isApiUpload = value == ExportMode.ApiUpload;
            _isBoth = value == ExportMode.Both;
            OnPropertyChanged(nameof(IsLocalExport));
            OnPropertyChanged(nameof(IsApiUpload));
            OnPropertyChanged(nameof(IsBoth));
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

    private bool _isApiUpload;
    public bool IsApiUpload
    {
        get => _isApiUpload;
        set
        {
            if (!SetProperty(ref _isApiUpload, value) || !value) return;
            SelectedMode = ExportMode.ApiUpload;
        }
    }

    private bool _isBoth;
    public bool IsBoth
    {
        get => _isBoth;
        set
        {
            if (!SetProperty(ref _isBoth, value) || !value) return;
            SelectedMode = ExportMode.Both;
        }
    }

    private string _outputDirectory = string.Empty;
    public string OutputDirectory
    {
        get => _outputDirectory;
        set => SetProperty(ref _outputDirectory, value);
    }

    private string _apiUrl = "https://stg.api.getyusr.com";
    public string ApiUrl
    {
        get => _apiUrl;
        set => SetProperty(ref _apiUrl, value);
    }

    private string _erpUser = string.Empty;
    public string ErpUser
    {
        get => _erpUser;
        set => SetProperty(ref _erpUser, value);
    }

    private string _erpPassword = string.Empty;
    public string ErpPassword
    {
        get => _erpPassword;
        set => SetProperty(ref _erpPassword, value);
    }

    private bool _isAuthenticated;
    public bool IsAuthenticated
    {
        get => _isAuthenticated;
        set
        {
            SetProperty(ref _isAuthenticated, value);
            OnPropertyChanged(nameof(AuthStatusText));
            OnPropertyChanged(nameof(AuthStatusColor));
        }
    }

    private bool _isSigningIn;
    public bool IsSigningIn
    {
        get => _isSigningIn;
        set => SetProperty(ref _isSigningIn, value);
    }

    public string AuthStatusText => IsAuthenticated
        ? LocalizationService.Instance["EoApiConnected"]
        : LocalizationService.Instance["EoApiNotConnected"];

    public string AuthStatusColor => IsAuthenticated ? "#388E3C" : "#F57C00";

    public ICommand BrowseOutputCommand { get; }
    public ICommand SignInCommand { get; }
    public ICommand SignOutCommand { get; }
    public ICommand StartMigrationCommand { get; }
    public ICommand BackCommand { get; }

    public ExportOptionsViewModel(
        INavigationService navigation,
        IDialogService dialog,
        MainViewModel mainVm,
        IAppSettingsService settings,
        IErpAuthService erpAuth,
        IApiUploadService apiUpload)
    {
        _navigation = navigation;
        _dialog = dialog;
        _mainVm = mainVm;
        _settings = settings;
        _erpAuth = erpAuth;
        _apiUpload = apiUpload;

        BrowseOutputCommand = new RelayCommand(_ => BrowseOutput());
        SignInCommand = new AsyncRelayCommand(async _ => await SignInAsync());
        SignOutCommand = new AsyncRelayCommand(async _ => await SignOutAsync());
        StartMigrationCommand = new AsyncRelayCommand(async _ => await StartMigrationAsync());
        BackCommand = new RelayCommand(_ => _navigation.NavigateTo(AppPage.Template));

        RestoreSettings();
    }

    private void RestoreSettings()
    {
        var s = _settings.Current;
        if (s.LastExportMode.HasValue)
            _selectedMode = s.LastExportMode.Value;
        if (!string.IsNullOrWhiteSpace(s.LastOutputDirectory))
            _outputDirectory = s.LastOutputDirectory;

        _apiUrl = !string.IsNullOrWhiteSpace(s.ErpApiBaseUrl)
            ? s.ErpApiBaseUrl
            : "https://stg.api.getyusr.com";

        _erpUser = s.ErpUserIdentifier ?? "";

        _erpPassword = s.ErpPasswordEncrypted ?? "";

        IsAuthenticated = _erpAuth.IsAuthenticated;
    }

    private async Task SignInAsync()
    {
        if (string.IsNullOrWhiteSpace(ErpUser))
        {
            _dialog.ShowWarning(LocalizationService.Instance["EoEmailRequired"]);
            return;
        }
        if (string.IsNullOrWhiteSpace(ErpPassword))
        {
            _dialog.ShowWarning(LocalizationService.Instance["EoPasswordRequired"]);
            return;
        }

        IsSigningIn = true;
        StatusMessage = LocalizationService.Instance["EoSigningIn"];

        try
        {
            await _erpAuth.SignInAsync(ErpUser, ErpPassword);
            IsAuthenticated = true;
            StatusMessage = LocalizationService.Instance["EoSignInSuccess"];

            var s = _settings.Current;
            s.ErpUserIdentifier = ErpUser;
            s.ErpPasswordEncrypted = ErpPassword;
            s.ErpApiBaseUrl = ApiUrl;
            _ = _settings.SaveAsync();
        }
        catch (Exception ex)
        {
            IsAuthenticated = false;
            _dialog.ShowError(string.Format(LocalizationService.Instance["ErrEoSignInFailed"], ex.Message));
            StatusMessage = LocalizationService.Instance["EoSignInFailedStatus"];
        }
        finally
        {
            IsSigningIn = false;
        }
    }

    private async Task SignOutAsync()
    {
        await _erpAuth.SignOutAsync();
        IsAuthenticated = false;
        StatusMessage = LocalizationService.Instance["EoSignedOut"];
    }

    private void BrowseOutput()
    {
        var path = _dialog.ShowSaveFileDialog("Migration_Output.xlsx");
        if (path != null)
            OutputDirectory = System.IO.Path.GetDirectoryName(path) ?? string.Empty;
    }

    public async Task CheckApiHealthAsync()
    {
        if (!IsApiUpload && !IsBoth) return;

        try
        {
            var health = await _apiUpload.CheckApiHealthAsync();
            StatusMessage = health.IsAvailable
                ? LocalizationService.Instance["ApiHealthOk"]
                : LocalizationService.Instance["ApiHealthFailed"];
        }
        catch (Exception ex)
        {
            StatusMessage = $"{LocalizationService.Instance["ApiHealthFailed"]}: {ex.Message}";
        }
    }

    private async Task StartMigrationAsync()
    {
        if ((IsLocalExport || IsBoth) && string.IsNullOrWhiteSpace(OutputDirectory))
        {
            _dialog.ShowWarning(LocalizationService.Instance["OutputDirectoryRequired"]);
            return;
        }

        if ((IsApiUpload || IsBoth) && !IsAuthenticated)
        {
            _dialog.ShowWarning(LocalizationService.Instance["WarnEoSignInBeforeUpload"]);
            return;
        }

        var request = _mainVm.CurrentRequest;
        request.ExportMode = SelectedMode;
        request.OutputDirectory = OutputDirectory;
        request.ApiBaseUrl = ApiUrl;

        var s = _settings.Current;
        s.LastExportMode = SelectedMode;
        s.LastOutputDirectory = OutputDirectory;
        s.ErpApiBaseUrl = ApiUrl;
        s.ErpUserIdentifier = ErpUser;
        s.ErpPasswordEncrypted = ErpPassword;
        _ = _settings.SaveAsync();

        _mainVm.LastResult = null;
        _mainVm.ShouldStartMigration = true;
        await _mainVm.SaveDraftAsync(AppWizardStep.Progress);
        _navigation.NavigateTo(AppPage.Progress);
    }
}
