using System.Collections.ObjectModel;
using System.Windows.Input;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Domain.Entities;
using Migrix.Wpf.Services;
namespace Migrix.Wpf.ViewModels;

public sealed class MappingConfigViewModel : ViewModelBase
{
    private readonly IMappingConfigurationService _mappingService;
    private readonly IAssistantService _assistant;
    private readonly IMigrationLogger _logger;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialog;
    private readonly ISchemaCacheService _schemaCache;
    private readonly MainViewModel _mainVm;

    public ObservableCollection<FieldMappingDto> FieldMappings { get; } = [];

    private FieldMappingDto _selectedMapping = null!;
    public FieldMappingDto SelectedMapping
    {
        get => _selectedMapping;
        set => SetProperty(ref _selectedMapping, value);
    }

    private string _sourceTableName = string.Empty;
    public string SourceTableName
    {
        get => _sourceTableName;
        set => SetProperty(ref _sourceTableName, value);
    }

    private bool _suggestionAvailable;
    public bool SuggestionAvailable
    {
        get => _suggestionAvailable;
        set => SetProperty(ref _suggestionAvailable, value);
    }

    private string _suggestionText = string.Empty;
    public string SuggestionText
    {
        get => _suggestionText;
        set => SetProperty(ref _suggestionText, value);
    }

    private MappingConfigurationDto? _suggestedProfile;
    private string _currentTableName = string.Empty;

    private string _newSourceField = string.Empty;
    public string NewSourceField
    {
        get => _newSourceField;
        set
        {
            if (SetProperty(ref _newSourceField, value))
                OnPropertyChanged(nameof(CanAddNewMapping));
        }
    }

    private string _newTargetField = string.Empty;
    public string NewTargetField
    {
        get => _newTargetField;
        set
        {
            if (SetProperty(ref _newTargetField, value))
                OnPropertyChanged(nameof(CanAddNewMapping));
        }
    }

    private bool _showNewMappingForm;
    public bool ShowNewMappingForm
    {
        get => _showNewMappingForm;
        set => SetProperty(ref _showNewMappingForm, value);
    }

    public bool CanAddNewMapping =>
        !string.IsNullOrWhiteSpace(NewSourceField) &&
        !string.IsNullOrWhiteSpace(NewTargetField);

    public bool HasFieldMappings => FieldMappings.Count > 0;

    public ICommand AutoMapCommand { get; }
    public ICommand AddMappingCommand { get; }
    public ICommand RemoveMappingCommand { get; }
    public ICommand ConfirmAddMappingCommand { get; }
    public ICommand CancelAddMappingCommand { get; }
    public ICommand LoadProfileCommand { get; }
    public ICommand SaveProfileCommand { get; }
    public ICommand AcceptSuggestionCommand { get; }
    public ICommand IgnoreSuggestionCommand { get; }
    public ICommand NextCommand { get; }
    public ICommand BackCommand { get; }

    public MappingConfigViewModel(
        IMappingConfigurationService mappingService,
        IAssistantService assistant,
        IMigrationLogger logger,
        INavigationService navigation,
        IDialogService dialog,
        ISchemaCacheService schemaCache,
        MainViewModel mainVm)
    {
        _mappingService = mappingService;
        _assistant = assistant;
        _logger = logger;
        _navigation = navigation;
        _dialog = dialog;
        _schemaCache = schemaCache;
        _mainVm = mainVm;

        AutoMapCommand = new AsyncRelayCommand(async _ => await AutoMapAsync());
        AddMappingCommand = new RelayCommand(_ => ShowNewMappingForm = true);
        RemoveMappingCommand = new RelayCommand(_ => RemoveMapping(), _ => SelectedMapping != null);
        ConfirmAddMappingCommand = new RelayCommand(_ => ConfirmAddMapping(), _ => CanAddNewMapping);
        CancelAddMappingCommand = new RelayCommand(_ => CancelAddMapping());
        LoadProfileCommand = new AsyncRelayCommand(async _ => await LoadProfilesAsync());
        SaveProfileCommand = new AsyncRelayCommand(async _ => await SaveProfileAsync());
        AcceptSuggestionCommand = new RelayCommand(_ => AcceptSuggestion());
        IgnoreSuggestionCommand = new RelayCommand(_ => IgnoreSuggestion());
        NextCommand = new AsyncRelayCommand(async _ => await GoToExportAsync());
        BackCommand = new RelayCommand(_ => _navigation.NavigateTo(AppPage.DataPreview));
    }

    public async Task OnNavigatedToAsync()
    {
        FieldMappings.Clear();
        SuggestionAvailable = false;
        _suggestedProfile = null;
        ShowNewMappingForm = false;
        NewSourceField = "";
        NewTargetField = "";

        var tableName = _mainVm.CurrentRequest.LegacyTableName;
        if (string.IsNullOrWhiteSpace(tableName))
            return;

        SourceTableName = tableName;

        if (_mainVm.CurrentRequest.MappingProfileId.HasValue)
        {
            try
            {
                await LoadProfileFieldsAsync(_mainVm.CurrentRequest.MappingProfileId.Value);
                await CheckForSuggestionsAsync(tableName);
                return;
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to load profile: {ex.Message}", nameof(MappingConfigViewModel));
            }
        }

        if (_mainVm.CurrentRequest.InlineFieldMappings is { Count: > 0 })
        {
            foreach (var mapping in _mainVm.CurrentRequest.InlineFieldMappings)
                FieldMappings.Add(CloneMapping(mapping));
            StatusMessage = string.Format(
                LocalizationService.Instance["MsgLoadedInlineMappings"],
                FieldMappings.Count);
            await CheckForSuggestionsAsync(tableName);
            return;
        }

        LoadSourceColumns();
        OnPropertyChanged(nameof(HasFieldMappings));
    }

    private async Task LoadProfileFieldsAsync(Guid profileId)
    {
        var profile = await _mappingService.GetProfileByIdAsync(profileId);
        foreach (var rule in profile.MappingRules.OrderBy(r => r.OrdinalPosition))
        {
            FieldMappings.Add(new FieldMappingDto
            {
                SourceField = rule.SourceField,
                TargetField = rule.TargetField,
                DataType = rule.DataType.ToString(),
                DefaultValue = rule.DefaultValue,
                IsRequired = rule.IsRequired,
                TransformationExpression = rule.TransformationExpression,
                OrdinalPosition = rule.OrdinalPosition
            });
        }

        StatusMessage = string.Format(LocalizationService.Instance["MsgLoadedProfileName"], profile.Name);
    }

    private static FieldMappingDto CloneMapping(FieldMappingDto mapping) => new()
    {
        SourceField = mapping.SourceField,
        TargetField = mapping.TargetField,
        DataType = mapping.DataType,
        DefaultValue = mapping.DefaultValue,
        IsRequired = mapping.IsRequired,
        TransformationExpression = mapping.TransformationExpression,
        OrdinalPosition = mapping.OrdinalPosition
    };

    private void LoadSourceColumns()
    {
        var config = _mainVm.CurrentRequest.ConnectionConfig;
        var tableName = _mainVm.CurrentRequest.LegacyTableName;
        if (config == null || string.IsNullOrWhiteSpace(tableName)) return;

        SourceTableName = tableName;
        var key = _schemaCache.BuildKey(config);
        var schema = _schemaCache.TryGetTable(key, tableName);
        if (schema == null) return;

        foreach (var col in schema.Columns)
        {
            FieldMappings.Add(new FieldMappingDto
            {
                SourceField = col.ColumnName,
                TargetField = "",
                DataType = MapDataType(col.DataType),
                IsRequired = !col.IsNullable || col.IsPrimaryKey,
                OrdinalPosition = col.OrdinalPosition
            });
        }

        StatusMessage = string.Format(LocalizationService.Instance["MsgLoadedColumns"], schema.Columns.Count, tableName);
        OnPropertyChanged(nameof(HasFieldMappings));
        _ = CheckForSuggestionsAsync(tableName);
    }

    public async Task CheckForSuggestionsAsync(string tableName)
    {
        _currentTableName = tableName;
        SourceTableName = tableName;

        try
        {
            var profiles = await _assistant.FindMatchingProfilesAsync(tableName);
            var matching = profiles.Count > 0 ? profiles[0] : null;

            if (matching != null)
            {
                _suggestedProfile = matching;
                SuggestionText = string.Format(
                    LocalizationService.Instance["McSuggestionPrompt"],
                    matching.ProfileName,
                    tableName);
                SuggestionAvailable = true;
            }
            else
            {
                SuggestionAvailable = false;
            }
        }
        catch
        {
            SuggestionAvailable = false;
        }
    }

    private Task AutoMapAsync()
    {
        if (FieldMappings.Count == 0)
        {
            _dialog.ShowWarning(LocalizationService.Instance["WarnNoSourceColumns"]);
            return Task.CompletedTask;
        }

        IsBusy = true;
        StatusMessage = LocalizationService.Instance["MsgAutoMapping"];

        try
        {
            var erpFieldNames = _mainVm.CurrentRequest.ErpEntityName ?? "Entity";
            _logger.LogInfo($"Auto-mapping {FieldMappings.Count} fields to '{erpFieldNames}'");

            foreach (var mapping in FieldMappings)
                mapping.TargetField = SuggestTargetField(mapping.SourceField);

            StatusMessage = string.Format(LocalizationService.Instance["MsgAutoMappedCount"], FieldMappings.Count);
        }
        catch (Exception ex)
        {
            _dialog.ShowError(string.Format(LocalizationService.Instance["ErrAutoMapFailed"], ex.Message));
        }
        finally
        {
            IsBusy = false;
        }

        return Task.CompletedTask;
    }

    private static string SuggestTargetField(string sourceField)
    {
        var common = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["id"] = "Id",
            ["name"] = "Name",
            ["code"] = "Code",
            ["title"] = "Title",
            ["description"] = "Description",
            ["createddate"] = "CreatedAt",
            ["modifieddate"] = "UpdatedAt",
            ["createdby"] = "CreatedBy",
            ["modifiedby"] = "UpdatedBy",
            ["isactive"] = "IsActive",
            ["isdeleted"] = "IsDeleted",
            ["deleteddate"] = "DeletedAt",
            ["email"] = "Email",
            ["phone"] = "Phone",
            ["mobile"] = "Mobile",
            ["address"] = "Address",
            ["city"] = "City",
            ["country"] = "Country",
            ["postalcode"] = "PostalCode",
            ["status"] = "Status",
            ["type"] = "Type",
            ["category"] = "Category",
            ["parentid"] = "ParentId",
            ["customerid"] = "CustomerId",
            ["orderid"] = "OrderId",
            ["productid"] = "ProductId",
            ["userid"] = "UserId",
            ["roleid"] = "RoleId",
            ["groupid"] = "GroupId",
            ["companyid"] = "CompanyId",
            ["branchid"] = "BranchId",
            ["notes"] = "Notes",
            ["comments"] = "Comments",
            ["remark"] = "Remarks",
            ["date"] = "Date",
            ["startdate"] = "StartDate",
            ["enddate"] = "EndDate",
            ["duedate"] = "DueDate",
            ["amount"] = "Amount",
            ["quantity"] = "Quantity",
            ["price"] = "Price",
            ["total"] = "Total",
            ["discount"] = "Discount",
            ["tax"] = "Tax",
            ["currency"] = "Currency",
            ["exchangerate"] = "ExchangeRate",
            ["reference"] = "Reference",
            ["documentno"] = "DocumentNumber",
            ["batchno"] = "BatchNumber",
            ["serialno"] = "SerialNumber",
            ["accountno"] = "AccountNumber",
        };

        var key = sourceField.Replace("_", "").Replace("-", "").Trim();
        return common.TryGetValue(key, out var mapped) ? mapped : ToPascalCase(sourceField);
    }

    private static string ToPascalCase(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;
        var parts = input.Split(['_', '-', ' '], StringSplitOptions.RemoveEmptyEntries);
        return string.Concat(parts.Select(p =>
            p.Length > 0 ? char.ToUpper(p[0]) + p[1..].ToLower() : ""));
    }

    private static string MapDataType(string dbType)
    {
        return dbType.ToLowerInvariant() switch
        {
            "int" or "bigint" or "smallint" or "tinyint" => "Integer",
            "decimal" or "numeric" or "float" or "real" or "money" => "Decimal",
            "bit" or "boolean" or "bool" => "Boolean",
            "date" or "datetime" or "datetime2" or "smalldatetime" or "timestamp" => "DateTime",
            "char" or "varchar" or "nvarchar" or "text" or "ntext" => "String",
            "uniqueidentifier" or "uuid" or "guid" => "Guid",
            _ => "String"
        };
    }

    private void ConfirmAddMapping()
    {
        if (!CanAddNewMapping) return;

        var source = NewSourceField.Trim();
        var target = NewTargetField.Trim();
        FieldMappings.Add(new FieldMappingDto
        {
            SourceField = source,
            TargetField = target,
            DataType = "String",
            OrdinalPosition = FieldMappings.Count
        });

        NewSourceField = "";
        NewTargetField = "";
        ShowNewMappingForm = false;
        StatusMessage = string.Format(LocalizationService.Instance["MsgAddedMapping"], source, target);
    }

    private void CancelAddMapping()
    {
        NewSourceField = "";
        NewTargetField = "";
        ShowNewMappingForm = false;
    }

    private void RemoveMapping()
    {
        if (SelectedMapping != null)
            FieldMappings.Remove(SelectedMapping);
    }

    private void AcceptSuggestion()
    {
        if (_suggestedProfile == null) return;

        FieldMappings.Clear();
        foreach (var mapping in _suggestedProfile.FieldMappings)
            FieldMappings.Add(mapping);

        SuggestionAvailable = false;
        StatusMessage = string.Format(LocalizationService.Instance["MsgLoadedProfileName"], _suggestedProfile.ProfileName);
    }

    private void IgnoreSuggestion()
    {
        SuggestionAvailable = false;
        _suggestedProfile = null!;
        StatusMessage = LocalizationService.Instance["MsgSuggestionIgnored"];
    }

    private async Task LoadProfilesAsync()
    {
        try
        {
            var profiles = await _mappingService.GetProfilesAsync();
            var names = profiles.Select(p => p.Name).ToList();

            if (names.Count == 0)
            {
                _dialog.ShowInfo(LocalizationService.Instance["InfoNoSavedProfiles"]);
                return;
            }

            var chosen = _dialog.ShowSelection(LocalizationService.Instance["PromptSelectProfile"], names);
            if (chosen == null) return;

            var profile = profiles.First(p => p.Name == chosen);
            FieldMappings.Clear();
            foreach (var r in profile.MappingRules)
                FieldMappings.Add(new FieldMappingDto
                {
                    SourceField = r.SourceField,
                    TargetField = r.TargetField,
                    DataType = r.DataType.ToString(),
                    DefaultValue = r.DefaultValue,
                    IsRequired = r.IsRequired,
                    TransformationExpression = r.TransformationExpression,
                    OrdinalPosition = r.OrdinalPosition
                });

            StatusMessage = string.Format(LocalizationService.Instance["MsgLoadedProfileName"], chosen);
        }
        catch (Exception ex)
        {
            _dialog.ShowError(string.Format(LocalizationService.Instance["ErrLoadProfilesFailed"], ex.Message));
        }
    }

    private async Task SaveProfileAsync()
    {
        try
        {
            var name = _dialog.ShowInput(LocalizationService.Instance["PromptProfileName"],
                $"{SourceTableName}{LocalizationService.Instance["DefaultProfileNameSuffix"]}");
            if (string.IsNullOrWhiteSpace(name)) return;

            var config = new MappingConfigurationDto
            {
                ProfileName = name,
                LegacyTableName = SourceTableName,
                ErpEntityName = _mainVm.CurrentRequest.ErpEntityName,
                TemplateId = _mainVm.CurrentRequest.TemplateId ?? string.Empty,
                FieldMappings = [.. FieldMappings]
            };

            await _mappingService.CreateProfileAsync(config);
            _dialog.ShowInfo(string.Format(LocalizationService.Instance["InfoProfileSaved"], name));
        }
        catch (Exception ex)
        {
            _dialog.ShowError(string.Format(LocalizationService.Instance["ErrSaveProfileFailed"], ex.Message));
        }
    }

    private async Task GoToExportAsync()
    {
        _mainVm.CurrentRequest.InlineFieldMappings = FieldMappings.ToList();
        await _mainVm.SaveDraftAsync(AppWizardStep.Export);
        _navigation.NavigateTo(AppPage.Export);
    }
}
