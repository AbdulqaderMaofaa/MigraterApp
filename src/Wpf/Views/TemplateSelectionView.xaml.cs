using System.Windows.Controls;
using System.Windows.Data;
using Migrix.Wpf.ViewModels;

namespace Migrix.Wpf.Views;

public partial class TemplateSelectionView : UserControl
{
    public TemplateSelectionView(TemplateSelectionViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        Loaded += async (_, _) => await viewModel.RefreshTemplatesAsync();
    }

    private void TemplateFilterBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        var view = CollectionViewSource.GetDefaultView(TemplateListView.ItemsSource);
        var filter = TemplateFilterBox.Text;
        view.Filter = o =>
        {
            if (string.IsNullOrWhiteSpace(filter))
                return true;
            return o is Migrix.Application.DTOs.TemplateInfoDto t
                && (t.Name?.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0
                    || t.Description?.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0);
        };
        view.Refresh();
    }
}
