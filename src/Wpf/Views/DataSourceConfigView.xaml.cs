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
        };
    }

    private void ServerComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.Count == 0 || e.AddedItems[0] is not string server)
            return;

        if (!string.Equals(_viewModel.Server, server, StringComparison.Ordinal))
            _viewModel.Server = server;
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
