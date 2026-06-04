using System.Windows.Controls;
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
}
