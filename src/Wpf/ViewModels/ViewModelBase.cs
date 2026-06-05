using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Migrix.Wpf.ViewModels;

public abstract class ViewModelBase : INotifyPropertyChanged
{
    private static Action<Exception>? _commandExceptionHandler;

    public static void SetCommandExceptionHandler(Action<Exception> handler)
        => _commandExceptionHandler = handler;

    internal static void NotifyCommandException(Exception ex)
    {
        try { _commandExceptionHandler?.Invoke(ex); }
        catch { System.Diagnostics.Debug.WriteLine(ex); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set => SetProperty(ref _isBusy, value);
    }

    private string _statusMessage = "";
    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
