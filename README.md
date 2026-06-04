# MigraterApp

**Migrix** — بذكاء، من القديم إلى الجديد.

A WPF desktop application for migrating data from legacy database systems to modern platforms. Built with .NET 8 and Clean Architecture, Migrix guides you through a structured 7-step migration wizard with full Arabic/English bilingual support.

---

## Overview

Migrix connects to legacy databases (SQL Server or PostgreSQL), extracts table schemas and data, maps legacy fields to target fields using configurable profiles, optionally applies data transformations, and exports the result to Excel files and/or uploads it to a REST API (Yusr ERP).

The application is designed for technical users who need a repeatable, auditable migration process with logging, progress tracking, and history management.

| Property | Value |
|---|---|
| **Platform** | Windows (.NET 8 Desktop) |
| **UI Framework** | WPF (MVVM) |
| **Language** | C# |
| **Target Framework** | `net8.0-windows` |
| **UI Languages** | العربية (Arabic) / English |
| **Architecture** | Clean Architecture (Domain, Application, Infrastructure, Presentation) |

---

## Architecture

```
src/
├── Domain/                    Core business logic & enterprise-wide rules
│   ├── Entities/              MigrationJob, MappingProfile, MappingRule, etc.
│   ├── Enums/                 MigrationStatus, DatabaseProvider, ExportMode, etc.
│   ├── Events/                Domain events
│   └── ValueObjects/          ConnectionConfig, FieldMapping, etc.
│
├── Application/               Application use cases & orchestration
│   ├── Interfaces/            IDataExtractor, IStorageService, IErpAuthService (17 interfaces)
│   ├── Services/              MigrationEngine, MappingConfigurationService, ValidationService
│   ├── DTOs/                  MigrationRequest, MigrationResult, ProgressInfo, etc.
│   └── DependencyInjection    Service registration extensions
│
├── Infrastructure/            External concerns & implementations
│   ├── DataAccess/            LegacyDataExtractor (Dapper), DataTransformer, SchemaCacheService
│   ├── ApiIntegration/        ErpApiClient, ErpAuthService, ApiUploadService, Polly retry handler
│   ├── ExcelProcessing/       ExcelTemplateService, ExcelPopulator, ExcelTemplateValidator
│   ├── FileExport/            FileExportService
│   ├── Logging/               SerilogMigrationLogger
│   ├── Repositories/          MigrationJobRepository (JSON-based persistence)
│   ├── Storage/               StorageService, AppSettingsService
│   └── DependencyInjection    Service registration extensions
│
├── Shared/                    Cross-cutting concerns
│   ├── Exceptions/            ConnectionFailedException, MigrationException, etc.
│   ├── Helpers/               Guard, DataTableHelper
│   └── Extensions/
│
└── Wpf/                       Presentation layer (WPF)
    ├── Views/                 12 XAML UserControls (Welcome → Settings)
    ├── ViewModels/            14 ViewModels + ViewModelBase + RelayCommand
    ├── Services/              NavigationService, DialogService, LocalizationService
    ├── Converters/            BoolToVisibility, InverseBoolean, StatusToColor
    ├── Styles/                ModernStyles.xaml (theme & typography)
    └── Resources/             RESX string resources
```

### Layer Dependencies

```
Wpf ──┬── Application ──┬── Domain
      │                  └── Shared
      │
      └── Infrastructure ──┬── Application
                           ├── Domain
                           └── Shared
```

Dependencies flow **inward** — the Domain layer has no external dependencies.

---

## Migration Workflow (7 Steps)

| Step | View | Description |
|---|---|---|
| 0 | **Welcome** | Entry screen with quick start, recent migration history |
| 1 | **DataSourceConfig** | Configure legacy database connection (SQL Server / PostgreSQL) |
| 2 | **DataPreview** | Preview table schema and sample data |
| 3 | **MappingConfig** | Map legacy fields → target fields; auto-map, save/load profiles |
| 4 | **TemplateSelection** | Choose Excel template or skip (blank export) |
| 5 | **ExportOptions** | Choose export mode: Local file, API upload, or both |
| 6 | **MigrationProgress** | Real-time progress bar, stage indicator, cancel support |
| 7 | **MigrationResult** | Summary: records processed, failed, duration, open output file |

Additional views: **ImportHistoryView** (migration log), **StorageSettingsView** (location & backup), **SettingsView** (API config).

---

## Technology Stack

### Presentation
- **WPF** (.NET 8, `Microsoft.NET.Sdk`)
- **MVVM** with `INotifyPropertyChanged` & `RelayCommand`
- **Microsoft.Extensions.DependencyInjection** / **Hosting** (DI container)
- Custom `LocalizeExtension` MarkupExtension for XAML-safe localization

### Data Access
- **Dapper** 2.1.79 — lightweight ORM for legacy database extraction
- **Npgsql** 8.0.6 — PostgreSQL provider
- **Microsoft.Data.SqlClient** 6.0.1 — SQL Server provider

### Export
- **ClosedXML** 0.102.3 — Excel (.xlsx) file generation
- **System.Net.Http** — API upload to Yusr ERP

### Infrastructure
- **Polly** 8.5.2 — HTTP retry & resilience policies
- **Serilog** 4.3.1 with File & Console sinks — structured logging
- **System.Text.Json** — JSON serialization for persistence & API

---

## Getting Started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)
- Visual Studio 2022 (v17.8+) with **Desktop development with .NET** workload
- For PostgreSQL: A running instance with the target database
- For SQL Server: A running instance with the target database

### Build & Run

```bash
# Clone the repository
git clone <repo-url>
cd MigraterApp

# Restore & build
dotnet restore
dotnet build --nologo

# Run (default culture: ar-SA)
dotnet run --project src/Wpf/Migrix.Wpf.csproj
```

Build output: `src/Wpf/bin/Debug/net8.0-windows/Migrix.Wpf.exe`

### Configuration

The application connects to:
- **Yusr ERP API** — configure base URL in `App.xaml.cs` (default: `https://stg.api.getyusr.com`)
- **Legacy databases** — entered at runtime through DataSourceConfigView

Persistent data (migration jobs, settings, logs) is stored at:
```
%APPDATA%\Migrix\
```

---

## Project Details

### Key NuGet Packages

| Package | Version | Purpose |
|---|---|---|
| `Microsoft.Extensions.Hosting` | 10.0.8 | DI container & application lifecycle |
| `ClosedXML` | 0.102.3 | Excel file generation |
| `Dapper` | 2.1.79 | Legacy DB data extraction |
| `Npgsql` | 8.0.6 | PostgreSQL connectivity |
| `Microsoft.Data.SqlClient` | 6.0.1 | SQL Server connectivity |
| `Serilog` | 4.3.1 | Structured logging |
| `Polly` | 8.5.2 | HTTP resilience policies |
| `Microsoft.Extensions.Http` | 10.0.8 | HTTP client factory |

### Localization

The application uses a custom `LocalizationService` singleton with an indexer `this[string key]`:

- Primary language: **العربية** (Arabic, RTL)
- Secondary language: **English**
- Toggle language at runtime
- All UI strings are bound via `{local:Localize Key}` in XAML
- RESX files (`Strings.ar.resx`, `Strings.resx`) provide additional resource strings

### Persistence

- Migration jobs are persisted as JSON files via `MigrationJobRepository`
- Application settings stored in `appsettings.json` under the app data directory
- Job history retained for viewing and re-execution

### Logging

- **Serilog** writes to structured log files
- Log location: `%APPDATA%\Migrix\Logs\`
- Console sink active in development

---

## Development Notes

### Project Conventions

- **Nullable**: enabled project-wide
- **ImplicitUsings**: enabled
- **File-scoped namespaces** used throughout
- **Primary constructors** used in Domain entities
- **`sealed`** applied to all classes unless designed for inheritance
- **`ICommand`** implementations use `RelayCommand` / `DelegateCommand`

### Designer Considerations

The XAML designer (Visual Studio) may show XDG errors at design time due to the `App.xaml.cs` constructor building a full DI container. To restore Design view:

1. Clean the designer cache:
   ```powershell
   Remove-Item "$env:LOCALAPPDATA\Microsoft\VisualStudio\*\ComponentModelCache" -Recurse -Force
   ```
2. Restart Visual Studio
3. Rebuild the solution

---

## License

Proprietary — for internal use.
