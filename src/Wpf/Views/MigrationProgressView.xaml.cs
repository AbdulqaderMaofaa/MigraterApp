using System.Windows.Controls;
using Migrix.Wpf.ViewModels;

namespace Migrix.Wpf.Views;

public partial class MigrationProgressView : UserControl
{
    public MigrationProgressView(MigrationProgressViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        Loaded += (_, _) =>
        {
            if (viewModel.ShouldAutoStart())
                viewModel.StartCommand.Execute(null);
        };
    }
}
