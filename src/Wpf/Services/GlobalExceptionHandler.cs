using System;
using System.Threading.Tasks;
using System.Windows;
using Migrix.Application.Interfaces;
using Migrix.Shared.Localization;

namespace Migrix.Wpf.Services;

public sealed class GlobalExceptionHandler
{
    private readonly IMigrationLogger? _logger;

    public GlobalExceptionHandler(IMigrationLogger? logger)
    {
        _logger = logger;
    }

    public void NotifyCommandException(Exception ex)
    {
        _logger?.LogError($"Command error: {ex.Message}", nameof(GlobalExceptionHandler), ex.ToString());
        try
        {
            MessageBox.Show(ex.Message, LocalizedStrings.Get("DialogError"),
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch (Exception notifyEx)
        {
            _logger?.LogError($"Failed to show command error: {notifyEx.Message}",
                nameof(GlobalExceptionHandler), notifyEx.ToString());
        }
    }

    public void Initialize()
    {
        try
        {
            System.Windows.Application.Current.DispatcherUnhandledException += OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
            TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        }
        catch (Exception ex)
        {
            try { _logger?.LogError($"Failed to initialize global exception handler: {ex.Message}", nameof(GlobalExceptionHandler), ex.ToString()); } catch { }
        }
    }

    private void OnDispatcherUnhandledException(object? sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
    {
        try
        {
            _logger?.LogError($"Unhandled UI exception: {e.Exception.Message}", nameof(GlobalExceptionHandler), e.Exception.ToString());

            // Attempt a simple user notification without throwing
            try
            {
                MessageBox.Show(LocalizedStrings.Format("ErrUnexpectedError", e.Exception.Message),
                    LocalizedStrings.Get("DialogError"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch { }

            e.Handled = true;
        }
        catch { }
    }

    private void OnDomainUnhandledException(object? sender, UnhandledExceptionEventArgs e)
    {
        try
        {
            var ex = e.ExceptionObject as Exception;
            _logger?.LogError($"Unhandled domain exception: {ex?.Message ?? e.ExceptionObject?.ToString()}", nameof(GlobalExceptionHandler), ex?.ToString());
        }
        catch { }
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        try
        {
            _logger?.LogError($"Unobserved task exception: {e.Exception.Message}", nameof(GlobalExceptionHandler), e.Exception.ToString());
            e.SetObserved();
        }
        catch { }
    }
}
