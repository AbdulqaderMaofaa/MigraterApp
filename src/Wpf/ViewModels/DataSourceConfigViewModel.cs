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
    private readonly IMigrationLogger _logger;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialog;
    private readonly MainViewModel _mainVm;
    private readonly IAppSettingsService _settings;
    private readonly ISchemaCacheService _schemaCache;
    private CancellationTokenSource _loadDbCts = null!;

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
        set => SetProperty(ref _userId, value);
    }

    private string _password = string.Empty;
    public string Password
    {
        get => _password;
        set => SetProperty(ref _password, value);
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
            Tables.Clear();
            SelectedTable = null!;
            Server = "";
            _schemaCache.Clear();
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
        set => SetProperty(ref _useWindowsAuth, value);
    }

    private bool _trustServerCertificate;
    public bool TrustServerCertificate
    {
        get => _trustServerCertificate;
        set => SetProperty(ref _trustServerCertificate, value);
    }

    private bool _connectionTested;
    public bool ConnectionTested
    {
        get => _connectionTested;
        set => SetProperty(ref _connectionTested, value);
    }

    private string _selectedTable = string.Empty;
    public string SelectedTable
    {
        get => _selectedTable;
        set
        {
            if (SetProperty(ref _selectedTable, value))
                OnPropertyChanged(nameof(CanProceed));
        }
    }

    public ObservableCollection<string> Servers { get; } = [];
    public ObservableCollection<string> Databases { get; } = [];
    public ObservableCollection<string> Tables { get; } = [];

    public bool CanProceed => !string.IsNullOrWhiteSpace(SelectedTable) && ConnectionTested;

    public ICommand TestConnectionCommand { get; }
    public ICommand NextCommand { get; }
    public ICommand DiscoverServersCommand { get; }

    public DataSourceConfigViewModel(
        IDataExtractor extractor,
        IMigrationLogger logger,
        INavigationService navigation,
        IDialogService dialog,
        MainViewModel mainVm,
        IAppSettingsService settings,
        ISchemaCacheService schemaCache)
    {
        _extractor = extractor;
        _logger = logger;
        _navigation = navigation;
        _dialog = dialog;
        _mainVm = mainVm;
        _settings = settings;
        _schemaCache = schemaCache;

        TestConnectionCommand = new AsyncRelayCommand(async _ => await TestConnectionAsync());
        NextCommand = new RelayCommand(_ => Next(), _ => CanProceed);
        DiscoverServersCommand = new AsyncRelayCommand(async _ => await DiscoverServersAsync());

        RestoreLastConnection();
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
    }

    private async Task DiscoverServersAsync()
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
    }

    private async Task DebouncedLoadDatabasesAsync()
    {
        _loadDbCts?.Cancel();
        _loadDbCts = new CancellationTokenSource();
        try { await Task.Delay(500, _loadDbCts.Token); }
        catch (TaskCanceledException) { return; }

        if (string.IsNullOrWhiteSpace(_server))
            return;

        Databases.Clear();
        Database = null!;
        ConnectionTested = false;
        Tables.Clear();
        SelectedTable = null!;
        _schemaCache.Clear();
        StatusMessage = LocalizationService.Instance["DsLoadingDatabases"];
        try
        {
            var dbs = await _extractor.GetDatabasesAsync(_server, UseWindowsAuth, UserId, Password, _databaseType);
            foreach (var db in dbs)
                Databases.Add(db);
            StatusMessage = Databases.Count > 0
                ? string.Format(LocalizationService.Instance["DsDatabasesFound"], Databases.Count)
                : LocalizationService.Instance["DsNoDatabasesFound"];
        }
        catch (Exception ex)
        {
            StatusMessage = string.Format(LocalizationService.Instance["ErrDsLoadDatabases"], ex.Message);
            if (!string.IsNullOrWhiteSpace(_server))
                _dialog.ShowWarning(string.Format(LocalizationService.Instance["WarnDsServerConnection"], _server, ex.Message));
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
                await LoadTablesAsync(config);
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

    private async Task LoadTablesAsync(ConnectionConfig config)
    {
        StatusMessage = LocalizationService.Instance["LoadingTables"];

        try
        {
            _schemaCache.Invalidate(config);
            var tables = await _schemaCache.GetTablesAsync(config,
                () => _extractor.GetAvailableTablesAsync(config));
            Tables.Clear();
            foreach (var table in tables)
                Tables.Add(table.TableName);

            var tablesMsg = string.Format(LocalizationService.Instance["TablesFound"], tables.Count);
            StatusMessage = tablesMsg;
            _logger.LogInfo($"Loaded {tables.Count} tables from {Database}");

            _mainVm.CurrentRequest.ConnectionConfig = config;
        }
        catch (Exception ex)
        {
            StatusMessage = string.Format(LocalizationService.Instance["ErrGeneric"], ex.Message);
            _dialog.ShowError(string.Format(LocalizationService.Instance["ErrDsLoadTablesFailed"], ex.Message));
        }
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
        _mainVm.CurrentRequest.LegacyTableName = SelectedTable;
        _mainVm.CurrentRequest.ConnectionConfig = GetConfig();
        SaveSettings();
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
