using System.Windows.Controls;
using System.Windows.Data;
using Migrix.Wpf.ViewModels;

namespace Migrix.Wpf.Views;

public partial class ImportHistoryView : UserControl
{
    public ImportHistoryView(ImportHistoryViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        Loaded += async (_, _) => await viewModel.LoadHistoryAsync();
    }

    private void HistoryFilterBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        var view = CollectionViewSource.GetDefaultView(HistoryListView.ItemsSource);
        var filter = HistoryFilterBox.Text;
        view.Filter = o =>
        {
            if (string.IsNullOrWhiteSpace(filter))
                return true;
            return o is Migrix.Application.DTOs.ImportHistoryDto h
                && (h.TableName?.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0
                    || h.TemplateName?.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0);
        };
        view.Refresh();
    }
}
