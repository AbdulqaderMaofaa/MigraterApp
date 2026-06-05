# Desktop Migration Tool - System Architecture

## 1. High-Level Architecture (Clean Architecture)

```
┌──────────────────────────────────────────────────────────────────┐
│                    PRESENTATION LAYER (WPF)                      │
│  ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌──────────────────┐   │
│  │  Views   │ │ViewModels│ │Controls  │ │   Converters     │   │
│  └────┬─────┘ └────┬─────┘ └──────────┘ └──────────────────┘   │
│       │             │                                            │
│  ┌────▼─────────────▼────────────────────────────────────────┐  │
│  │                    Service Locator / DI                    │  │
│  └─────────────────────────┬─────────────────────────────────┘  │
└─────────────────────────────┼────────────────────────────────────┘
                              │
┌─────────────────────────────┼────────────────────────────────────┐
│              APPLICATION LAYER (Business Logic)                  │
│  ┌──────────────────────────────────────────────────────────┐   │
│  │                    MigrationEngine                       │   │
│  │  ┌────────────┐ ┌──────────┐ ┌──────────┐ ┌─────────┐  │   │
│  │  │ Extractor  │ │Transform │ │ Populator│ │ Uploader│  │   │
│  │  └────────────┘ └──────────┘ └──────────┘ └─────────┘  │   │
│  └──────────────────────────────────────────────────────────┘   │
│  ┌──────────────────────────────────────────────────────────┐   │
│  │  Interfaces (Ports)     │     DTOs     │    Mapping      │   │
│  └──────────────────────────────────────────────────────────┘   │
└─────────────────────────────┼────────────────────────────────────┘
                              │
┌─────────────────────────────┼────────────────────────────────────┐
│              DOMAIN LAYER (Enterprise Business Rules)            │
│  ┌──────────────┐ ┌──────────────┐ ┌────────────────────────┐   │
│  │   Entities   │ │  ValueObjects│ │        Enums           │   │
│  └──────────────┘ └──────────────┘ └────────────────────────┘   │
└─────────────────────────────┼────────────────────────────────────┘
                              │
┌─────────────────────────────┼────────────────────────────────────┐
│           INFRASTRUCTURE LAYER (Adapters / Implementations)      │
│  ┌──────────────┐ ┌──────────────┐ ┌──────────┐ ┌──────────┐   │
│  │ Data Access  │ │ Excel Proc. │ │ API Int. │ │ Logging  │   │
│  │ (Dapper/SQL) │ │ (ClosedXML) │ │(HttpClient│ │(Serilog) │   │
│  └──────────────┘ └──────────────┘ └──────────┘ └──────────┘   │
└──────────────────────────────────────────────────────────────────┘
```

## 2. Data Flow Diagram

```
┌─────────────┐    ① Extract     ┌──────────────┐    ② Transform    ┌────────────────┐
│  Legacy DB  │ ───────────────▶ │  Raw Data    │ ────────────────▶ │  Mapped Data   │
│  (Source)   │                  │  (DataTable) │                   │  (ERP Ready)   │
└─────────────┘                  └──────────────┘                   └───────┬────────┘
                                                                           │
                                                           ③              │
                                                    ┌───────▼────────┐    │
                                                    │  Excel Template │◄───┘
                                                    │  (from API)    │   ④
                                                    └───────┬────────┘    │
                                                            │ ⑤ Fill     │
                                                    ┌───────▼────────┐    │
                                                    │  Populated     │    │
                                                    │  Excel File    │    │
                                                    └───────┬────────┘    │
                                                            │              │
                                            ┌───────────────┼──────┐      │
                                            │               │      │      │
                                     ┌──────▼──────┐ ┌──────▼──────┐    │
                                     │ Save Local  │ │ Upload API  │    │
                                     │ (.xlsx)     │ │ (to ERP)    │    │
                                     └─────────────┘ └─────────────┘    │
                                                                        │
                                                    ┌───────────────────┘
                                                    │
                                              ┌─────▼─────┐
                                              │  Result /  │
                                              │   Report   │
                                              └───────────┘
```

## 3. Migration Workflow

```
┌─────────────────────────────────────────────────────────────────────┐
│                       MIGRATION WORKFLOW                            │
├─────────────────────────────────────────────────────────────────────┤
│                                                                     │
│  Step 1: Configure Legacy DB Connection                              │
│    → Test connection, load available tables                         │
│                                                                     │
│  Step 2: Select Source Data                                         │
│    → Choose tables/views from legacy system                         │
│    → Preview data sample before proceeding                          │
│                                                                     │
│  Step 3: Load Mapping Configuration                                 │
│    → Load predefined mappings or create new ones                    │
│    → Map source fields to target ERP fields                         │
│                                                                     │
│  Step 4: Load Excel Template                                        │
│    → Download from ERP API or load from disk                        │
│    → Validate template structure against mapping                    │
│                                                                     │
│  Step 5: Execute Migration                                          │
│    → Extract → Transform → Populate Excel                           │
│    → Show real-time progress bars                                   │
│    → Handle errors per record                                       │
│                                                                     │
│  Step 6: Export / Upload                                            │
│    → Save Excel file locally                                        │
│    → Optionally upload to ERP API                                   │
│    → Generate migration report                                      │
│                                                                     │
└─────────────────────────────────────────────────────────────────────┘
```

## 4. Module Breakdown

### 4.1 Domain Layer (MigraterApp.Domain)
```
├── Entities/
│   ├── MigrationJob.cs          # Migration job aggregate
│   ├── MappingProfile.cs        # Set of mapping rules
│   ├── MappingRule.cs           # Single field mapping rule
│   ├── LegacyTableSchema.cs     # Legacy table metadata
│   └── MigrationLogEntry.cs     # Log entry
├── Enums/
│   ├── MigrationStatus.cs       # Job status states
│   ├── MappingDataType.cs       # Data type enum
│   ├── LogLevel.cs              # Severity levels
│   └── ExportMode.cs            # Export destination
├── ValueObjects/
│   ├── ConnectionConfig.cs      # DB connection details
│   ├── TransformationRule.cs    # Data transformation spec
│   └── FieldMapping.cs          # Source→Target mapping
└── Events/
    └── MigrationProgressEvent.cs # Domain event
```

### 4.2 Application Layer (MigraterApp.Application)
```
├── Interfaces/
│   ├── IMigrationEngine.cs
│   ├── IDataExtractor.cs
│   ├── IDataTransformer.cs
│   ├── IExcelTemplateService.cs
│   ├── IExcelPopulator.cs
│   ├── IFileExportService.cs
│   ├── IApiUploadService.cs
│   ├── IMappingConfigurationService.cs
│   ├── IProgressTracker.cs
│   ├── IMigrationLogger.cs
│   ├── IValidationService.cs
│   └── ILegacyDatabaseFactory.cs
├── DTOs/
│   ├── MigrationRequest.cs
│   ├── MigrationResult.cs
│   ├── MigrationJobState.cs     # Persisted wizard + job state
│   ├── MappingConfigurationDto.cs
│   └── …
├── Services/
│   ├── MigrationEngine.cs       # Batch extract (1000), validation abort
│   ├── MigrationJobMapper.cs    # Request ↔ job state
│   ├── MappingConfigurationService.cs
│   └── ValidationService.cs     # Validates SourceField (not TargetField)
└── Mapping/                    # Manual field-mapping logic via MappingConfigurationService
```

### 4.3 Infrastructure Layer (MigraterApp.Infrastructure)
```
├── DataAccess/
│   ├── LegacyDatabaseFactory.cs
│   ├── LegacyDataExtractor.cs
│   └── SchemaReader.cs
├── ExcelProcessing/
│   ├── ExcelTemplateService.cs
│   ├── ExcelPopulator.cs
│   └── ExcelTemplateValidator.cs
├── ApiIntegration/
│   ├── ErpApiClient.cs
│   └── ApiUploadService.cs
├── Logging/
│   └── SerilogMigrationLogger.cs
└── Repositories/
    └── MigrationJobRepository.cs
```

### 4.4 Bootstrap Layer (Migrix.Bootstrap)
```
└── Composition root: registers Application + Infrastructure services
    without coupling WPF directly to Infrastructure implementations.
```

### 4.5 Presentation Layer (Migrix.Wpf)
```
├── Views/              # XAML only; no business logic
├── ViewModels/         # Navigate via AppPage enum (not View types)
├── Services/
│   ├── NavigationService.cs   # Maps AppPage → View factory
│   ├── DialogService.cs
│   ├── LocalizationService.cs
│   └── AppPage.cs             # Welcome, DataSource, Mapping, …
└── App.xaml            # DI host; references Bootstrap
```

**Navigation decoupling:** ViewModels call `INavigationService.NavigateTo(AppPage.X)`.
Only `NavigationService` and `MainWindow` know which View type each page uses.

**Job resume:** `MainViewModel.SaveDraftAsync` persists wizard state via
`IMigrationJobRepository` at each step. `WelcomeViewModel.LoadLastJobAsync`
restores `MigrationRequest` and navigates to `LastWizardStep`.

### 4.6 Shared Layer (Migrix.Shared)
```
├── Exceptions/
├── Helpers/
│   └── DataTableHelper.cs
└── Json/
    └── MigrixJsonOptions.cs
```

## 5. Key Design Patterns

| Pattern | Usage |
|---------|-------|
| **Strategy** | Multiple data extraction strategies (SQL, Excel, CSV) |
| **Repository** | Data access abstraction for legacy DB |
| **Factory** | Creating database connections |
| **Observer** | Progress tracking via IProgress<T> |
| **Mediator** | Cross-service communication |
| **MVVM** | WPF UI pattern |
| **Dependency Injection** | Throughout all layers |
| **Unit of Work** | Migration job transaction management |

## 6. API Contract (ERP Web System)

### GET /api/templates
Returns available Excel templates:
```json
{
  "templates": [
    {
      "id": "cust-import-v2",
      "name": "Customer Import Template",
      "version": "2.1",
      "sheets": ["Instructions", "Data"],
      "fields": [
        {"name": "CustomerCode", "type": "string", "required": true, "maxLength": 20},
        {"name": "CustomerName", "type": "string", "required": true, "maxLength": 100},
        {"name": "TaxId", "type": "string", "required": false, "maxLength": 15}
      ]
    }
  ]
}
```

### GET /api/templates/{id}/download
Returns the Excel template file (binary).

### POST /api/migration/upload
Accepts the filled Excel file:
```
Content-Type: multipart/form-data
Body: { "file": <xlsx>, "templateId": "cust-import-v2" }
```

## 7. Error Handling Strategy

```
┌────────────────┐
│ Extract Error  │────▶ Log + Continue (skip record) or Abort job
└────────────────┘
┌────────────────┐
│ Transform Err  │────▶ Log + Skip or Apply default value
└────────────────┘
┌────────────────┐
│ Excel WriteErr │────▶ Log + Retry (3 attempts) then skip
└────────────────┘
┌────────────────┐
│ Upload Error   │────▶ Log + Queue for retry + Save local fallback
└────────────────┘
```

## 8. Scalability Considerations

- **Batch extraction**: `MigrationEngine` processes up to 1000 records per batch
- **Validation abort**: Critical validation errors stop the job before upload
- **Job persistence**: SQLite-backed `MigrationJobRepository` for resume
- **Future**: Streaming extraction and parallel table reads (not yet implemented)

## 9. Technology Stack

| Component | Technology |
|-----------|------------|
| Runtime | .NET 8 (LTS) |
| UI | WPF with MVVM |
| DI | Microsoft.Extensions.DependencyInjection |
| Excel | ClosedXML (MIT License) |
| Legacy DB | Dapper + System.Data.SqlClient |
| Logging | Serilog (File + Console) |
| API Client | HttpClientFactory / RestSharp |
| Testing | xUnit + FluentAssertions (`tests/Migrix.Tests`) |
| CI | GitHub Actions (`.github/workflows/ci.yml`) |
| Serialization | System.Text.Json (`MigrixJsonOptions`) |
| Job store | SQLite via `MigrationJobRepository` |
| Localization | `Migrix.Shared.Localization.LocalizedStrings` (ar/en); WPF `LocalizationService` delegates to it |
