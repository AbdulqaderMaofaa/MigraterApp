namespace Migrix.Wpf.Services;

public interface IDialogService
{
    void ShowInfo(string message, string title = "Information");
    void ShowWarning(string message, string title = "Warning");
    void ShowError(string message, string title = "Error");
    bool ShowConfirm(string message, string title = "Confirm");
    string? ShowOpenFileDialog(string filter = "Excel Files (*.xlsx)|*.xlsx|All Files (*.*)|*.*");
    string? ShowSaveFileDialog(string defaultFileName, string filter = "Excel Files (*.xlsx)|*.xlsx");
    string? ShowInput(string prompt, string defaultValue = "");
    string? ShowSelection(string prompt, IReadOnlyList<string> options);
    string? ShowFolderBrowserDialog();
}
