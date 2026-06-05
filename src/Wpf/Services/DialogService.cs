using System.Windows;
using Migrix.Shared.Localization;

namespace Migrix.Wpf.Services;

public sealed class DialogService : IDialogService
{
    public void ShowInfo(string message, string? title = null)
    {
        MessageBox.Show(message, title ?? LocalizedStrings.Get("DialogInformation"),
            MessageBoxButton.OK, MessageBoxImage.Information);
    }

    public void ShowWarning(string message, string? title = null)
    {
        MessageBox.Show(message, title ?? LocalizedStrings.Get("DialogWarning"),
            MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    public void ShowError(string message, string? title = null)
    {
        MessageBox.Show(message, title ?? LocalizedStrings.Get("DialogError"),
            MessageBoxButton.OK, MessageBoxImage.Error);
    }

    public bool ShowConfirm(string message, string? title = null)
    {
        var result = MessageBox.Show(message, title ?? LocalizedStrings.Get("DialogConfirm"),
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        return result == MessageBoxResult.Yes;
    }

    public string? ShowOpenFileDialog(string filter = "Excel Files (*.xlsx)|*.xlsx|All Files (*.*)|*.*")
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = filter,
            CheckFileExists = true
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? ShowSaveFileDialog(string defaultFileName, string filter = "Excel Files (*.xlsx)|*.xlsx")
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            FileName = defaultFileName,
            Filter = filter
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? ShowInput(string prompt, string defaultValue = "")
    {
        var inputBox = new InputDialog(prompt, defaultValue);
        return inputBox.ShowDialog() == true ? inputBox.InputText : null;
    }

    public string? ShowSelection(string prompt, IReadOnlyList<string> options)
    {
        var dialog = new SelectionDialog(prompt, options.ToList());
        return dialog.ShowDialog() == true ? dialog.SelectedItem : null;
    }

    public string? ShowFolderBrowserDialog()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            ValidateNames = false,
            CheckFileExists = false,
            CheckPathExists = true,
            FileName = LocalizedStrings.Get("SelectFolder")
        };
        if (dialog.ShowDialog() == true)
            return System.IO.Path.GetDirectoryName(dialog.FileName);
        return null;
    }
}
