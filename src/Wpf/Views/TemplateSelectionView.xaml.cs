using System.Windows.Controls;
using Migrix.Wpf.ViewModels;

namespace Migrix.Wpf.Views;

public partial class TemplateSelectionView : UserControl
{
    public TemplateSelectionView(TemplateSelectionViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
