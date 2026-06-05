namespace Migrix.Wpf.Services;

public interface IDialogService
{
    void ShowInfo(string message, string? title = null);
    void ShowWarning(string message, string? title = null);
    void ShowError(string message, string? title = null);
    bool ShowConfirm(string message, string? title = null);
    string? ShowOpenFileDialog(string filter = "Excel Files (*.xlsx)|*.xlsx|All Files (*.*)|*.*");
    string? ShowSaveFileDialog(string defaultFileName, string filter = "Excel Files (*.xlsx)|*.xlsx");
    string? ShowInput(string prompt, string defaultValue = "");
    string? ShowSelection(string prompt, IReadOnlyList<string> options);
    string? ShowFolderBrowserDialog();
}
