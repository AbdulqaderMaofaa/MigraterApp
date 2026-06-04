using System.Windows;

namespace Migrix.Wpf.Services;

public sealed class InputDialog : Window
{
    private readonly System.Windows.Controls.TextBox _inputBox;

    public string InputText => _inputBox.Text;

    public InputDialog(string prompt, string defaultValue = "")
    {
        Title = "Input";
        Width = 400;
        Height = 180;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Owner = System.Windows.Application.Current.MainWindow;

        var stack = new System.Windows.Controls.StackPanel { Margin = new Thickness(16) };

        var label = new System.Windows.Controls.TextBlock
        {
            Text = prompt,
            Margin = new Thickness(0, 0, 0, 12),
            TextWrapping = TextWrapping.Wrap
        };

        _inputBox = new System.Windows.Controls.TextBox
        {
            Text = defaultValue,
            Margin = new Thickness(0, 0, 0, 16)
        };

        var btnPanel = new System.Windows.Controls.StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right
        };

        var okBtn = new System.Windows.Controls.Button
        {
            Content = "OK",
            Width = 80,
            Height = 30,
            Margin = new Thickness(0, 0, 8, 0),
            IsDefault = true
        };
        okBtn.Click += (_, _) => { DialogResult = true; };

        var cancelBtn = new System.Windows.Controls.Button
        {
            Content = "Cancel",
            Width = 80,
            Height = 30,
            IsCancel = true
        };

        btnPanel.Children.Add(okBtn);
        btnPanel.Children.Add(cancelBtn);

        stack.Children.Add(label);
        stack.Children.Add(_inputBox);
        stack.Children.Add(btnPanel);

        Content = stack;
        _inputBox.Focus();
    }
}
