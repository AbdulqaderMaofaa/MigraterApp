using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Migrix.Wpf.ViewModels;

namespace Migrix.Wpf.Views;

public partial class DataSourceConfigView : UserControl
{
    private readonly DataSourceConfigViewModel _viewModel;

    public DataSourceConfigView(DataSourceConfigViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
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

    private void TablesFilterBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        var view = CollectionViewSource.GetDefaultView(TablesListBox.ItemsSource);
        var filter = TablesFilterBox.Text;
        view.Filter = o =>
        {
            if (string.IsNullOrWhiteSpace(filter))
                return true;
            return o is MigrationViewItem item &&
                   item.DisplayName.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
        };
        view.Refresh();
    }
}
