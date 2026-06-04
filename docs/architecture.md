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
│   ├── MappingConfigurationDto.cs
│   ├── LegacyTablePreviewDto.cs
│   ├── TemplateInfoDto.cs
│   ├── ProgressInfo.cs
│   └── FieldMappingDto.cs
├── Services/
│   ├── MigrationEngine.cs       # Orchestrator
│   ├── MappingConfigurationService.cs
│   └── ValidationService.cs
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

### 4.4 Presentation Layer (MigraterApp.Wpf)
```
├── Views/
│   ├── MainWindow.xaml
│   ├── WelcomeView.xaml
│   ├── DataSourceConfigView.xaml
│   ├── DataPreviewView.xaml
│   ├── MappingConfigView.xaml
│   ├── TemplateSelectionView.xaml
│   ├── ExportOptionsView.xaml
│   ├── MigrationProgressView.xaml
│   └── MigrationResultView.xaml
├── ViewModels/
│   ├── MainViewModel.cs
│   ├── WelcomeViewModel.cs
│   ├── DataSourceConfigViewModel.cs
│   ├── DataPreviewViewModel.cs
│   ├── MappingConfigViewModel.cs
│   ├── TemplateSelectionViewModel.cs
│   ├── ExportOptionsViewModel.cs
│   ├── MigrationProgressViewModel.cs
│   └── MigrationResultViewModel.cs
├── Services/
│   ├── NavigationService.cs
│   └── DialogService.cs
├── Converters/
│   └── StatusToColorConverter.cs
└── App.xaml
```

### 4.5 Shared Layer (MigraterApp.Shared)
```
├── Exceptions/
│   ├── MigrationException.cs
│   ├── ConnectionFailedException.cs
│   ├── TemplateValidationException.cs
│   └── MappingConfigurationException.cs
├── Helpers/
│   ├── DataTableHelper.cs
│   └── Guard.cs
└── Extensions/
    ├── StringExtensions.cs
    └── DataExtensions.cs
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

- **Pagination**: Extract data in pages for large tables
- **Streaming**: Process records in streams (not all in memory)
- **Batch Processing**: Write Excel in batches of 500 records
- **Parallel Extraction**: Multiple tables extracted concurrently
- **Progress Granularity**: Report progress every N records (configurable N)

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
| Testing | xUnit + Moq + FluentAssertions |
| Serialization | System.Text.Json |
