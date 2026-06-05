using System.Windows.Controls;
using System.Windows.Data;
using Migrix.Wpf.ViewModels;

namespace Migrix.Wpf.Views;

public partial class MappingConfigView : UserControl
{
    private readonly MappingConfigViewModel _viewModel;

    public MappingConfigView(MappingConfigViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
        Loaded += async (_, _) => await _viewModel.OnNavigatedToAsync();
    }

    private void FieldFilterBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        var view = CollectionViewSource.GetDefaultView(MappingListView.ItemsSource);
        var filter = FieldFilterBox.Text;
        view.Filter = o =>
        {
            if (string.IsNullOrWhiteSpace(filter))
                return true;
            return o is Migrix.Application.DTOs.FieldMappingDto m
                && (m.SourceField?.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0
                    || m.TargetField?.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0);
        };
        view.Refresh();
    }
}
