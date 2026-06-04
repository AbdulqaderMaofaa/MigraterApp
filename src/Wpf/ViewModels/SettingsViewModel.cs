using System.Windows.Input;
using Migrix.Application.Interfaces;
using Migrix.Wpf.Services;

namespace Migrix.Wpf.ViewModels;

public sealed class SettingsViewModel : ViewModelBase
{
    private readonly IAppSettingsService _settings;
    private readonly IErpAuthService _erpAuth;
    private readonly NavigationService _navigation;
    private readonly DialogService _dialog;

    public SettingsViewModel(
        IAppSettingsService settings,
        IErpAuthService erpAuth,
        NavigationService navigation,
        DialogService dialog)
    {
        _settings = settings;
        _erpAuth = erpAuth;
        _navigation = navigation;
        _dialog = dialog;

        SaveCommand = new AsyncRelayCommand(async _ => await SaveAsync());
        TestConnectionCommand = new AsyncRelayCommand(async _ => await TestConnectionAsync());
        BackCommand = new RelayCommand(_ =>
            _navigation.NavigateTo(typeof(Views.WelcomeView)));

        LoadSettings();
    }

    private string _apiUrl = "https://stg.api.getyusr.com";
    public string ApiUrl
    {
        get => _apiUrl;
        set => SetProperty(ref _apiUrl, value);
    }

    private string _erpUser = "migrixapp@10minutes.email";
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

    private string _defaultOutputDir = string.Empty;
    public string DefaultOutputDir
    {
        get => _defaultOutputDir;
        set => SetProperty(ref _defaultOutputDir, value);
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

    private bool _isTesting;
    public bool IsTesting
    {
        get => _isTesting;
        set => SetProperty(ref _isTesting, value);
    }

    public string AuthStatusText => IsAuthenticated ? "متصل" : "غير متصل";
    public string AuthStatusColor => IsAuthenticated ? "#388E3C" : "#F57C00";

    public ICommand SaveCommand { get; }
    public ICommand TestConnectionCommand { get; }
    public ICommand BackCommand { get; }

    private void LoadSettings()
    {
        var s = _settings.Current;

        if (!string.IsNullOrWhiteSpace(s.ErpApiBaseUrl))
            _apiUrl = s.ErpApiBaseUrl;
        if (!string.IsNullOrWhiteSpace(s.ErpUserIdentifier))
            _erpUser = s.ErpUserIdentifier;
        if (!string.IsNullOrWhiteSpace(s.ErpPasswordEncrypted))
            _erpPassword = s.ErpPasswordEncrypted;
        if (!string.IsNullOrWhiteSpace(s.LastOutputDirectory))
            _defaultOutputDir = s.LastOutputDirectory;

        _isAuthenticated = _erpAuth.IsAuthenticated;
    }

    private async Task SaveAsync()
    {
        IsBusy = true;
        StatusMessage = "جارٍ حفظ الإعدادات...";

        try
        {
            var s = _settings.Current;
            s.ErpApiBaseUrl = ApiUrl;
            s.ErpUserIdentifier = ErpUser;
            s.ErpPasswordEncrypted = ErpPassword;
            s.LastOutputDirectory = DefaultOutputDir;
            await _settings.SaveAsync();

            StatusMessage = "تم حفظ الإعدادات بنجاح";
            _dialog.ShowInfo("تم حفظ الإعدادات بنجاح");
        }
        catch (Exception ex)
        {
            StatusMessage = $"خطأ في الحفظ: {ex.Message}";
            _dialog.ShowError($"فشل حفظ الإعدادات: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task TestConnectionAsync()
    {
        if (string.IsNullOrWhiteSpace(ApiUrl))
        {
            _dialog.ShowWarning("يرجى إدخال رابط API");
            return;
        }
        if (string.IsNullOrWhiteSpace(ErpUser) || string.IsNullOrWhiteSpace(ErpPassword))
        {
            _dialog.ShowWarning("يرجى إدخال البريد الإلكتروني وكلمة المرور");
            return;
        }

        IsTesting = true;
        StatusMessage = "جارٍ اختبار الاتصال...";

        try
        {
            var oldUrl = _settings.Current.ErpApiBaseUrl;
            try { await _erpAuth.SignInAsync(ErpUser, ErpPassword); }
            catch
            {
                IsAuthenticated = false;
                StatusMessage = "فشل الاتصال";
                _dialog.ShowError("فشل الاتصال بنظام Yusr. تحقق من الرابط وبيانات الدخول.");
                return;
            }

            IsAuthenticated = true;
            StatusMessage = "تم الاتصال بنجاح";
            _dialog.ShowInfo("تم الاتصال بنظام Yusr بنجاح");

            var s = _settings.Current;
            s.ErpApiBaseUrl = ApiUrl;
            s.ErpUserIdentifier = ErpUser;
            s.ErpPasswordEncrypted = ErpPassword;
            await _settings.SaveAsync();
        }
        catch (Exception ex)
        {
            IsAuthenticated = false;
            StatusMessage = $"فشل الاتصال: {ex.Message}";
        }
        finally
        {
            IsTesting = false;
        }
    }
}
