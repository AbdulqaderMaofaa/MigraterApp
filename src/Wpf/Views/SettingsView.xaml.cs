using System.Windows.Controls;
using Migrix.Wpf.ViewModels;

namespace Migrix.Wpf.Views;

public partial class SettingsView : UserControl
{
    public SettingsView(SettingsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        PasswordBox.PasswordChanged += (_, _) =>
            viewModel.ErpPassword = PasswordBox.Password;

        Loaded += (_, _) =>
        {
            if (!string.IsNullOrEmpty(viewModel.ErpPassword))
                PasswordBox.Password = viewModel.ErpPassword;
        };
    }
}
