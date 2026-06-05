using System.Windows.Input;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Wpf.Services;
namespace Migrix.Wpf.ViewModels;

public sealed class TemplateSelectionViewModel : ViewModelBase
{
    private readonly INavigationService _navigation;
    private readonly MainViewModel _mainVm;

    public string InfoMessage => LocalizationService.Instance["TsInfoMessage"];

    public ICommand NextCommand { get; }
    public ICommand BackCommand { get; }

    public TemplateSelectionViewModel(
        INavigationService navigation,
        MainViewModel mainVm)
    {
        _navigation = navigation;
        _mainVm = mainVm;

        NextCommand = new AsyncRelayCommand(async _ => await GoToExportAsync());
        BackCommand = new RelayCommand(_ => _navigation.NavigateTo(AppPage.Mapping));
    }

    private async Task GoToExportAsync()
    {
        await _mainVm.SaveDraftAsync(AppWizardStep.Export);
        _navigation.NavigateTo(AppPage.Export);
    }
}
