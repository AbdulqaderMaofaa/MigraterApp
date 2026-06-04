using System.Windows;

namespace Migrix.Wpf.Services;

public sealed class SelectionDialog : Window
{
    private readonly System.Windows.Controls.ListBox _listBox;

    public string? SelectedItem => _listBox.SelectedItem as string;

    public SelectionDialog(string prompt, List<string> options)
    {
        Title = "Select";
        Width = 400;
        Height = 350;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Owner = System.Windows.Application.Current.MainWindow;

        var stack = new System.Windows.Controls.StackPanel { Margin = new Thickness(16) };

        var label = new System.Windows.Controls.TextBlock
        {
            Text = prompt,
            Margin = new Thickness(0, 0, 0, 12),
            TextWrapping = System.Windows.TextWrapping.Wrap
        };

        _listBox = new System.Windows.Controls.ListBox
        {
            ItemsSource = options,
            Height = 200,
            Margin = new Thickness(0, 0, 0, 12)
        };
        _listBox.MouseDoubleClick += (_, _) => { DialogResult = true; };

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
        stack.Children.Add(_listBox);
        stack.Children.Add(btnPanel);

        Content = stack;
    }
}
