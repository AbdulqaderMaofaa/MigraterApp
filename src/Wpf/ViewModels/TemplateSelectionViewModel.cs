using System.Collections.ObjectModel;
using System.Windows.Input;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Wpf.Services;
using Migrix.Wpf.Views;

namespace Migrix.Wpf.ViewModels;

public sealed class TemplateSelectionViewModel : ViewModelBase
{
    private readonly IExcelTemplateService _templateService;
    private readonly IMigrationLogger _logger;
    private readonly NavigationService _navigation;
    private readonly DialogService _dialog;

    public ObservableCollection<TemplateInfoDto> AvailableTemplates { get; } = [];

    private TemplateInfoDto _selectedTemplate = null!;
    public TemplateInfoDto SelectedTemplate
    {
        get => _selectedTemplate;
        set => SetProperty(ref _selectedTemplate, value);
    }

    private bool _templateDownloaded;
    public bool TemplateDownloaded
    {
        get => _templateDownloaded;
        set => SetProperty(ref _templateDownloaded, value);
    }

    private readonly MainViewModel _mainVm;

    public ICommand RefreshTemplatesCommand { get; }
    public ICommand DownloadTemplateCommand { get; }
    public ICommand LoadFromFileCommand { get; }
    public ICommand SkipTemplateCommand { get; }
    public ICommand NextCommand { get; }
    public ICommand BackCommand { get; }

    public TemplateSelectionViewModel(
        IExcelTemplateService templateService,
        IMigrationLogger logger,
        NavigationService navigation,
        DialogService dialog,
        MainViewModel mainVm)
    {
        _templateService = templateService;
        _logger = logger;
        _navigation = navigation;
        _dialog = dialog;
        _mainVm = mainVm;

        RefreshTemplatesCommand = new AsyncRelayCommand(async _ => await RefreshTemplatesAsync());
        DownloadTemplateCommand = new AsyncRelayCommand(async _ => await DownloadTemplateAsync());
        LoadFromFileCommand = new RelayCommand(_ => LoadFromFile());
        SkipTemplateCommand = new RelayCommand(_ => SkipTemplate());
        NextCommand = new RelayCommand(_ => _navigation.NavigateTo<ExportOptionsView>());
        BackCommand = new RelayCommand(_ => _navigation.NavigateTo<MappingConfigView>());
    }

    private void SkipTemplate()
    {
        _mainVm.CurrentRequest.TemplateId = null;
        _navigation.NavigateTo<ExportOptionsView>();
    }

    public async Task RefreshTemplatesAsync()
    {
        IsBusy = true;
        StatusMessage = "Loading templates...";

        try
        {
            AvailableTemplates.Clear();
            var templates = await _templateService.GetAvailableTemplatesAsync();

            foreach (var t in templates)
                AvailableTemplates.Add(t);

            StatusMessage = $"Loaded {templates.Count} templates.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
            _dialog.ShowError($"Failed to load templates: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task DownloadTemplateAsync()
    {
        if (SelectedTemplate == null)
        {
            _dialog.ShowWarning("Please select a template first.");
            return;
        }

        IsBusy = true;
        StatusMessage = $"Downloading '{SelectedTemplate.Name}'...";

        try
        {
            var data = await _templateService.DownloadTemplateAsync(SelectedTemplate.Id);
            TemplateDownloaded = true;
            StatusMessage = $"Template '{SelectedTemplate.Name}' downloaded ({data.Length / 1024} KB).";
        }
        catch (Exception ex)
        {
            _dialog.ShowError($"Download failed: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void LoadFromFile()
    {
        var path = _dialog.ShowOpenFileDialog();
        if (path != null)
        {
            TemplateDownloaded = true;
            StatusMessage = $"Template loaded from: {path}";
        }
    }
}
