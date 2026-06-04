using System.Windows.Controls;
using Migrix.Wpf.ViewModels;

namespace Migrix.Wpf.Views;

public partial class WelcomeView : UserControl
{
    private readonly WelcomeViewModel _vm;

    public WelcomeView(WelcomeViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        _vm = viewModel;
        Loaded += async (_, _) => await _vm.LoadRecentAsync();
    }
}
