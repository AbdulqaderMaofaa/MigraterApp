using System.Windows.Controls;

namespace Migrix.Wpf.Services;

public interface INavigationService
{
    event Action<AppPage>? NavigationChanged;
    void Initialize(ContentControl host);
    void Register(AppPage page, Func<UserControl> factory);
    void Register<TView>(Func<UserControl> factory) where TView : UserControl;
    void NavigateTo(AppPage page);
    void NavigateTo<TView>() where TView : UserControl;
    void NavigateTo(Type viewType);
}
