using System.Windows.Controls;
using Migrix.Wpf.ViewModels;

namespace Migrix.Wpf.Views;

public partial class ExportOptionsView : UserControl
{
    public ExportOptionsView(ExportOptionsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        PasswordBox.PasswordChanged += (_, _) =>
            viewModel.ErpPassword = PasswordBox.Password;

        Loaded += async (_, _) =>
        {
            if (!string.IsNullOrEmpty(viewModel.ErpPassword))
                PasswordBox.Password = viewModel.ErpPassword;
            await viewModel.CheckApiHealthAsync();
        };
    }
}
