using System.Windows;
using System.Windows.Controls;
using Migrix.Wpf.ViewModels;

namespace Migrix.Wpf.Views;

public partial class DataSourceConfigView : UserControl
{
    public DataSourceConfigView(DataSourceConfigViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        PasswordBox.PasswordChanged += (_, _) =>
            viewModel.Password = PasswordBox.Password;
        Loaded += (_, _) =>
        {
            if (!string.IsNullOrEmpty(viewModel.RestoredPassword))
            {
                PasswordBox.Password = viewModel.RestoredPassword;
                viewModel.RestoredPassword = null;
            }
            if (PasswordBox.IsEnabled)
                PasswordBox.Focus();
        };
    }
}