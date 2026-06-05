using System.Collections.ObjectModel;
using System.Windows.Input;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Domain.Enums;
using Migrix.Domain.ValueObjects;
using Migrix.Wpf.Services;
namespace Migrix.Wpf.ViewModels;

public sealed class DataSourceConfigViewModel : ViewModelBase
{
    private readonly IDataExtractor _extractor;
    private readonly IMigrationSourceRegistry _sourceRegistry;
    private readonly IMappingConfigurationService _mappingService;
    private readonly IMigrationLogger _logger;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialog;
    private readonly MainViewModel _mainVm;
    private readonly IAppSettingsService _settings;
    private CancellationTokenSource _loadDbCts = null!;
    private Task? _discoverServersTask;

    private string _server = "";
    public string Server
    {
        get => _server;
        set
        {
            if (!SetProperty(ref _server, value)) return;
            _ = DebouncedLoadDatabasesAsync();
        }
    }

    private string _database = string.Empty;
    public string Database
    {
        get => _database;
        set => SetProperty(ref _database, value);
    }

    private string _userId = string.Empty;
    public string UserId
    {
        get => _userId;
        set
        {
            if (!SetProperty(ref _userId, value)) return;
            _ = DebouncedLoadDatabasesAsync();
        }
    }

    private string _password = string.Empty;
    public string Password
    {
        get => _password;
        set
        {
            if (!SetProperty(ref _password, value)) return;
            _ = DebouncedLoadDatabasesAsync();
        }
    }

    public string? RestoredPassword { get; set; }

    private DatabaseProvider _databaseType = DatabaseProvider.SqlServer;
    public DatabaseProvider DatabaseType
    {
        get => _databaseType;
        set
        {
            if (!SetProperty(ref _databaseType, value)) return;
            Servers.Clear();
            Databases.Clear();
            Database = null!;
            ConnectionTested = false;
            MigrationViews.Clear();
            SelectedView = null;
            Server = "";
            _ = DiscoverServersAsync();
        }
    }

    public IReadOnlyList<KeyValuePair<string, DatabaseProvider>> DatabaseTypes { get; } =
    [
        new KeyValuePair<string, DatabaseProvider>("SQL Server", DatabaseProvider.SqlServer),
        new KeyValuePair<string, DatabaseProvider>("PostgreSQL", DatabaseProvider.PostgreSql),
    ];

    private bool _useWindowsAuth = true;
    public bool UseWindowsAuth
    {
        get => _useWindowsAuth;
        set
        {
            if (!SetProperty(ref _useWindowsAuth, value)) return;
            _ = DebouncedLoadDatabasesAsync();
        }
    }

    private bool _trustServerCertificate = true;
    public bool TrustServerCertificate
    {
        get => _trustServerCertificate;
        set
        {
            if (!SetProperty(ref _trustServerCertificate, value)) return;
            _ = DebouncedLoadDatabasesAsync();
        }
    }

    private bool _connectionTested;
    public bool ConnectionTested
    {
        get => _connectionTested;
        set
        {
        if (SetProperty(ref _connectionTested, value))
        {
            OnPropertyChanged(nameof(CanProceed));
            OnPropertyChanged(nameof(ShowViewSelection));
            OnPropertyChanged(nameof(ShowBulkModeHint));
            System.Windows.Input.CommandManager.InvalidateRequerySuggested();
        }
        }
    }

    private ExportScope _exportScope = ExportScope.SingleEntity;
    public ExportScope ExportScope
    {
        get => _exportScope;
        set
        {
            if (!SetProperty(ref _exportScope, value)) return;
            _mainVm.CurrentRequest.ExportScope = value;
            OnPropertyChanged(nameof(IsSingleEntityMode));
            OnPropertyChanged(nameof(IsAllEntitiesMode));
            OnPropertyChanged(nameof(CanProceed));
            OnPropertyChanged(nameof(ShowViewSelection));
            OnPropertyChanged(nameof(ShowBulkModeHint));
            System.Windows.Input.CommandManager.InvalidateRequerySuggested();
        }
    }

    public bool IsSingleEntityMode
    {
        get => ExportScope == ExportScope.SingleEntity;
        set { if (value) ExportScope = ExportScope.SingleEntity; }
    }

    public bool IsAllEntitiesMode
    {
        get => ExportScope == ExportScope.AllEntities;
        set { if (value) ExportScope = ExportScope.AllEntities; }
    }

    public bool ShowViewSelection => ConnectionTested && IsSingleEntityMode;

    public bool ShowBulkModeHint => ConnectionTested && IsAllEntitiesMode;

    private MigrationViewItem? _selectedView;
    public MigrationViewItem? SelectedView
    {
        get => _selectedView;
        set
        {
            if (SetProperty(ref _selectedView, value))
            {
                ApplySelectedView(value);
                OnPropertyChanged(nameof(CanProceed));
                System.Windows.Input.CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public ObservableCollection<string> Servers { get; } = [];
    public ObservableCollection<string> Databases { get; } = [];
    public ObservableCollection<MigrationViewItem> MigrationViews { get; } = [];

    public bool CanProceed => ConnectionTested &&
        (IsAllEntitiesMode ? MigrationViews.Count > 0 : SelectedView != null);

    public ICommand TestConnectionCommand { get; }
    public ICommand NextCommand { get; }
    public ICommand DiscoverServersCommand { get; }

    public DataSourceConfigViewModel(
        IDataExtractor extractor,
        IMigrationSourceRegistry sourceRegistry,
        IMappingConfigurationService mappingService,
        IMigrationLogger logger,
        INavigationService navigation,
        IDialogService dialog,
        MainViewModel mainVm,
        IAppSettingsService settings)
    {
        _extractor = extractor;
        _sourceRegistry = sourceRegistry;
        _mappingService = mappingService;
        _logger = logger;
        _navigation = navigation;
        _dialog = dialog;
        _mainVm = mainVm;
        _settings = settings;

        TestConnectionCommand = new AsyncRelayCommand(async _ => await TestConnectionAsync());
        NextCommand = new RelayCommand(_ => Next(), _ => CanProceed);
        DiscoverServersCommand = new AsyncRelayCommand(async _ => await DiscoverServersAsync());

        RestoreLastConnection();

        _navigation.NavigationChanged += OnNavigationChanged;
    }

    private async void OnNavigationChanged(AppPage page)
    {
        if (page != AppPage.DataSource)
            return;

        await OnNavigatedToAsync();
    }

    public async Task OnNavigatedToAsync()
    {
        if (Servers.Count == 0)
            await DiscoverServersAsync();

        if (!string.IsNullOrWhiteSpace(_server))
            await DebouncedLoadDatabasesAsync();
    }

    private void RestoreLastConnection()
    {
        var s = _settings.Current;
        if (s.LastDatabaseProvider.HasValue)
        {
            _databaseType = s.LastDatabaseProvider.Value;
            OnPropertyChanged(nameof(DatabaseType));
        }
        if (!string.IsNullOrWhiteSpace(s.LastServer))
        {
            _server = s.LastServer;
            OnPropertyChanged(nameof(Server));
        }
        if (!string.IsNullOrWhiteSpace(s.LastDatabase))
        {
            _database = s.LastDatabase;
            OnPropertyChanged(nameof(Database));
        }
        else
        {
            _database = "NS20251";
            OnPropertyChanged(nameof(Database));
        }
        if (!string.IsNullOrWhiteSpace(s.LastUserId))
        {
            _userId = s.LastUserId;
            OnPropertyChanged(nameof(UserId));
        }
        _useWindowsAuth = s.LastUseWindowsAuth;
        OnPropertyChanged(nameof(UseWindowsAuth));
        RestoredPassword = s.LastPasswordEncrypted;
        if (!string.IsNullOrWhiteSpace(s.LastErpEntityName))
            _mainVm.CurrentRequest.ErpEntityName = s.LastErpEntityName;
        if (!string.IsNullOrWhiteSpace(s.LastOutputDirectory))
            _mainVm.CurrentRequest.OutputDirectory = s.LastOutputDirectory;

        if (!string.IsNullOrWhiteSpace(_server))
            _ = DebouncedLoadDatabasesAsync();

        _ = DiscoverServersAsync();
    }

    private Task DiscoverServersAsync()
    {
        if (_discoverServersTask is { IsCompleted: false })
            return _discoverServersTask;

        _discoverServersTask = DiscoverServersCoreAsync();
        return _discoverServersTask;
    }

    private async Task DiscoverServersCoreAsync()
    {
        StatusMessage = LocalizationService.Instance["DsDiscoveringServers"];
        try
        {
            var servers = await _extractor.GetAvailableServersAsync(_databaseType);
            Servers.Clear();
            foreach (var s in servers)
                Servers.Add(s);
            StatusMessage = Servers.Count > 0
                ? string.Format(LocalizationService.Instance["DsServersFound"], Servers.Count)
                : LocalizationService.Instance["DsNoServersFound"];
        }
        catch (Exception ex)
        {
            StatusMessage = string.Format(LocalizationService.Instance["ErrDsDiscoverServers"], ex.Message);
        }
        finally
        {
            _discoverServersTask = null;
        }
    }

    private async Task DebouncedLoadDatabasesAsync()
    {
        _loadDbCts?.Cancel();
        _loadDbCts = new CancellationTokenSource();
        try { await Task.Delay(500, _loadDbCts.Token); }
        catch (TaskCanceledException) { return; }

        if (string.IsNullOrWhiteSpace(_server))
            return;

        if (!UseWindowsAuth && (string.IsNullOrWhiteSpace(UserId) || string.IsNullOrWhiteSpace(Password)))
        {
            Databases.Clear();
            StatusMessage = LocalizationService.Instance["DsEnterCredentialsToLoadDatabases"];
            return;
        }

        Databases.Clear();
        ConnectionTested = false;
        MigrationViews.Clear();
        SelectedView = null;
        var previousDatabase = _database;
        StatusMessage = LocalizationService.Instance["DsLoadingDatabases"];
        try
        {
            var dbs = await _extractor.GetDatabasesAsync(
                _server, UseWindowsAuth, UserId, Password, _databaseType, TrustServerCertificate);
            foreach (var db in dbs)
                Databases.Add(db);

            if (!string.IsNullOrWhiteSpace(previousDatabase) &&
                Databases.Any(db => db.Equals(previousDatabase, StringComparison.OrdinalIgnoreCase)))
                Database = previousDatabase;
            else if (Databases.Count == 1)
                Database = Databases[0];

            StatusMessage = Databases.Count > 0
                ? string.Format(LocalizationService.Instance["DsDatabasesFound"], Databases.Count)
                : LocalizationService.Instance["DsNoDatabasesFound"];
        }
        catch (Exception ex)
        {
            StatusMessage = string.Format(LocalizationService.Instance["ErrDsLoadDatabases"], ex.Message);
            _logger.LogWarning($"Failed to load databases for '{_server}': {ex.Message}", nameof(DataSourceConfigViewModel));
        }
    }

    private async Task TestConnectionAsync()
    {
        if (string.IsNullOrWhiteSpace(_database))
        {
            _dialog.ShowWarning(LocalizationService.Instance["WarnDsSelectDatabase"]);
            return;
        }

        IsBusy = true;
        StatusMessage = LocalizationService.Instance["TestingConnection"];

        var config = GetConfig();

        try
        {
            var result = await _extractor.TestConnectionAsync(config);
            ConnectionTested = result;
            StatusMessage = result
                ? LocalizationService.Instance["ConnectionSuccess"]
                : LocalizationService.Instance["ConnectionFailed"];
            _logger.LogInfo(result ? "Connection test passed" : "Connection test failed",
                nameof(DataSourceConfigViewModel));

            if (result)
            {
                await LoadMigrationViewsAsync(config);
                SaveSettings();
            }
        }
        catch (Exception ex)
        {
            StatusMessage = string.Format(LocalizationService.Instance["ErrGeneric"], ex.Message);
            _dialog.ShowError(string.Format(LocalizationService.Instance["ErrDsConnectionFailed"], ex.Message));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadMigrationViewsAsync(ConnectionConfig config)
    {
        StatusMessage = LocalizationService.Instance["LoadingMigrationViews"];

        try
        {
            var registrySources = _sourceRegistry.GetAllSources();
            var tables = registrySources
                .Select(s => s.SourceTable)
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var existingTables = (await _extractor.GetExistingTableNamesAsync(config, tables!))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var profiles = await _mappingService.GetProfilesAsync();

            MigrationViews.Clear();
            foreach (var source in registrySources.OrderBy(s => s.ExportOrder))
            {
                if (string.IsNullOrWhiteSpace(source.SourceTable) ||
                    !existingTables.Contains(source.SourceTable))
                    continue;

                var profile = profiles.FirstOrDefault(p =>
                    p.LegacyTableName.Equals(source.ViewName, StringComparison.OrdinalIgnoreCase));

                MigrationViews.Add(new MigrationViewItem
                {
                    ViewName = source.ViewName,
                    ProfileName = source.ProfileName,
                    ErpEntityName = source.ErpEntityName,
                    TemplateId = source.TemplateId,
                    MappingProfileId = profile?.Id,
                    IsOptional = source.IsOptional
                });
            }

            var viewsMsg = MigrationViews.Count > 0
                ? string.Format(LocalizationService.Instance["MigrationSourcesFound"], MigrationViews.Count)
                : LocalizationService.Instance["DsNoMigrationSourcesFound"];
            StatusMessage = viewsMsg;
            _logger.LogInfo($"Loaded {MigrationViews.Count} migration source(s) from {Database}");

            if (MigrationViews.Count == 0)
                _dialog.ShowWarning(LocalizationService.Instance["WarnDsNoMigrationSources"]);

            _mainVm.CurrentRequest.ConnectionConfig = config;
            OnPropertyChanged(nameof(CanProceed));
            System.Windows.Input.CommandManager.InvalidateRequerySuggested();
        }
        catch (Exception ex)
        {
            StatusMessage = string.Format(LocalizationService.Instance["ErrGeneric"], ex.Message);
            _dialog.ShowError(string.Format(LocalizationService.Instance["ErrDsLoadTablesFailed"], ex.Message));
        }
    }

    private void ApplySelectedView(MigrationViewItem? view)
    {
        if (view == null)
            return;

        _mainVm.CurrentRequest.LegacyTableName = view.ViewName;
        _mainVm.CurrentRequest.ErpEntityName = view.ErpEntityName;
        _mainVm.CurrentRequest.TemplateId = view.TemplateId;
        _mainVm.CurrentRequest.MappingProfileId = view.MappingProfileId;
        _mainVm.CurrentRequest.JobName = view.ProfileName;
    }

    private void SaveSettings()
    {
        var s = _settings.Current;
        s.LastDatabaseProvider = _databaseType;
        s.LastServer = _server;
        s.LastDatabase = _database;
        s.LastUseWindowsAuth = _useWindowsAuth;
        s.LastUserId = _useWindowsAuth ? null : _userId;
        s.LastPasswordEncrypted = _useWindowsAuth ? null : _password;
        s.LastErpEntityName = _mainVm.CurrentRequest.ErpEntityName;
        s.LastOutputDirectory = _mainVm.CurrentRequest.OutputDirectory;
        _ = _settings.SaveAsync();
    }

    private async void Next()
    {
        _mainVm.CurrentRequest.ConnectionConfig = GetConfig();
        _mainVm.CurrentRequest.ExportScope = ExportScope;
        SaveSettings();

        if (IsAllEntitiesMode)
        {
            await _mainVm.SaveDraftAsync(AppWizardStep.Export);
            _navigation.NavigateTo(AppPage.Export);
            return;
        }

        if (SelectedView != null)
            ApplySelectedView(SelectedView);

        await _mainVm.SaveDraftAsync(AppWizardStep.DataPreview);
        _navigation.NavigateTo(AppPage.DataPreview);
    }

    private ConnectionConfig GetConfig() => new()
    {
        Server = Server,
        Database = Database,
        UserId = UseWindowsAuth ? null! : UserId,
        Password = UseWindowsAuth ? null! : Password,
        TrustedConnection = UseWindowsAuth,
        TrustServerCertificate = TrustServerCertificate,
        ConnectionTimeoutSeconds = 30,
        Provider = _databaseType
    };
}
