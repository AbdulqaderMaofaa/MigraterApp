using System.Windows.Controls;
using Migrix.Wpf.ViewModels;

namespace Migrix.Wpf.Views;

public partial class MappingConfigView : UserControl
{
    public MappingConfigView(MappingConfigViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
