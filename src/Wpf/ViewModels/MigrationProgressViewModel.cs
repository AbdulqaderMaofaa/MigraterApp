using System.Windows.Input;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Domain.Enums;
using Migrix.Wpf.Services;
namespace Migrix.Wpf.ViewModels;

public sealed class MigrationProgressViewModel : ViewModelBase
{
    private readonly IMigrationEngine _engine;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialog;
    private readonly IMigrationLogger _logger;
    private readonly MainViewModel _mainVm;

    private CancellationTokenSource? _cts;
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
        INavigationService navigation,
        IDialogService dialog,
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

    public bool ShouldAutoStart()
    {
        if (!_mainVm.ShouldStartMigration) return false;
        _mainVm.ShouldStartMigration = false;
        return true;
    }

    private async Task StartMigrationAsync()
    {
        IsRunning = true;
        _cts?.Dispose();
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
                _dialog.ShowError(LocalizationService.Instance["ErrNoConnectionConfigured"]);
                return;
            }

            Result = await _engine.ExecuteMigrationAsync(request, progress, _cts.Token);
            _mainVm.LastResult = Result;

            if (Result.Status == MigrationStatus.Cancelled)
            {
                _dialog.ShowWarning(LocalizationService.Instance["WarnMigrationCancelled"]);
            }
            else if (Result.Success)
            {
                _logger.LogInfo($"Migration completed: {Result.ProcessedRecords} processed.");
            }
            else
            {
                _dialog.ShowError(string.Format(LocalizationService.Instance["ErrMigrationFailed"], Result.ErrorMessage));
            }
        }
        catch (Exception ex)
        {
            _mainVm.LastResult = new MigrationResult
            {
                JobId = Guid.NewGuid(),
                JobName = _mainVm.CurrentRequest.JobName,
                Status = MigrationStatus.Failed,
                ErrorMessage = ex.Message,
                StartedAt = DateTime.UtcNow,
                CompletedAt = DateTime.UtcNow
            };
            _dialog.ShowError(string.Format(LocalizationService.Instance["ErrMigrationError"], ex.Message));
        }
        finally
        {
            IsRunning = false;
            _cts?.Dispose();
            _cts = null;
            _navigation.NavigateTo(AppPage.Result);
        }
    }

    private void CancelMigration()
    {
        if (_cts != null && !_cts.IsCancellationRequested)
        {
            _cts.Cancel();
            StatusMessage = LocalizationService.Instance["MsgCancelling"];
        }
    }
}
