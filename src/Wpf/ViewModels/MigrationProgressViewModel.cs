using System.Windows.Input;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Domain.Enums;
using Migrix.Wpf.Services;
using Migrix.Wpf.Views;

namespace Migrix.Wpf.ViewModels;

public sealed class MigrationProgressViewModel : ViewModelBase
{
    private readonly IMigrationEngine _engine;
    private readonly NavigationService _navigation;
    private readonly DialogService _dialog;
    private readonly IMigrationLogger _logger;
    private readonly MainViewModel _mainVm;

    private CancellationTokenSource _cts = null!;
    private string _stage = string.Empty;
    public string Stage
    {
        get => _stage;
        set => SetProperty(ref _stage, value);
    }

    private int _current;
    public int Current
    {
        get => _current;
        set => SetProperty(ref _current, value);
    }

    private int _total;
    public int Total
    {
        get => _total;
        set => SetProperty(ref _total, value);
    }

    private double _progressPercent;
    public double ProgressPercent
    {
        get => _progressPercent;
        set => SetProperty(ref _progressPercent, value);
    }

    private bool _isRunning;
    public bool IsRunning
    {
        get => _isRunning;
        set
        {
            SetProperty(ref _isRunning, value);
            OnPropertyChanged(nameof(CanCancel));
        }
    }

    public bool CanCancel => IsRunning;

    public MigrationResult Result { get; private set; } = null!;

    public ICommand StartCommand { get; }
    public ICommand CancelCommand { get; }

    public MigrationProgressViewModel(
        IMigrationEngine engine,
        NavigationService navigation,
        DialogService dialog,
        IMigrationLogger logger,
        MainViewModel mainVm)
    {
        _engine = engine;
        _navigation = navigation;
        _dialog = dialog;
        _logger = logger;
        _mainVm = mainVm;

        StartCommand = new AsyncRelayCommand(async _ => await StartMigrationAsync());
        CancelCommand = new RelayCommand(_ => CancelMigration());
    }

    private async Task StartMigrationAsync()
    {
        IsRunning = true;
        _cts = new CancellationTokenSource();

        try
        {
            var progress = new Progress<ProgressInfo>(p =>
            {
                Stage = p.Stage;
                Current = p.Current;
                Total = p.Total;
                ProgressPercent = p.Percentage;
                StatusMessage = p.StatusMessage ?? string.Empty;
            });

            var request = _mainVm.CurrentRequest;
            if (request.ConnectionConfig == null)
            {
                _dialog.ShowError("No connection configured. Please go back to step 1.");
                return;
            }

            Result = await _engine.ExecuteMigrationAsync(request, progress, _cts.Token);

            if (Result.Status == MigrationStatus.Cancelled)
            {
                _dialog.ShowWarning("Migration was cancelled.");
            }
            else if (Result.Success)
            {
                _logger.LogInfo($"Migration completed: {Result.ProcessedRecords} processed.");
            }
            else
            {
                _dialog.ShowError($"Migration failed: {Result.ErrorMessage}");
            }
        }
        catch (Exception ex)
        {
            _dialog.ShowError($"Migration error: {ex.Message}");
        }
        finally
        {
            IsRunning = false;
            _navigation.NavigateTo<MigrationResultView>();
        }
    }

    private void CancelMigration()
    {
        if (_cts != null && !_cts.IsCancellationRequested)
        {
            _cts.Cancel();
            StatusMessage = "Cancelling...";
        }
    }
}
