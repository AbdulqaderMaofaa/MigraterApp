using System.Windows.Controls;
using Migrix.Wpf.ViewModels;

namespace Migrix.Wpf.Views;

public partial class ExportOptionsView : UserControl
{
    public ExportOptionsView(ExportOptionsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        Loaded += (_, _) => viewModel.OnNavigatedTo();
    }
}
