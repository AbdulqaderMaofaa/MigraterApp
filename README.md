# مـِجـِريـكـس — MigraterApp

**Migrix** — أداة ذكية لترحيل قواعد البيانات القديمة إلى الأنظمة الحديثة.

تطبيق سطح مكتب (WPF) مبني على .NET 8 وفق مبادئ Clean Architecture، يرشدك خلال معالج ترحيل منظم من 7 خطوات مع دعم كامل للغة العربية والإنجليزية.

---

## نظرة عامة

يتيح Migrix الاتصال بقواعد البيانات القديمة (SQL Server أو PostgreSQL)، استخراج هيكل الجداول والبيانات، ربط الحقول القديمة بالحقول الجديدة باستخدام توصيفات قابلة للحفظ وإعادة الاستخدام، تطبيق تحويلات على البيانات عند الحاجة، ثم تصدير النتيجة إلى ملفات Excel و/أو رفعها إلى REST API (نظام Yusr).

صُمم التطبيق للمستخدمين التقنيين الذين يحتاجون عملية ترحيل قابلة للتكرار مع توثيق كامل عبر السجلات وتتبع التقدم وإدارة السجل التاريخي.

| الخاصية | القيمة |
|---|---|
| **المنصة** | Windows (.NET 8 Desktop) |
| **إطار العمل** | WPF (MVVM) |
| **لغة البرمجة** | C# |
| **الإطار المستهدف** | `net8.0-windows` |
| **لغات الواجهة** | العربية (افتراضي) / English |
| **العمارة** | Clean Architecture (Domain, Application, Infrastructure, Presentation) |

---

## العمارة

```
src/
├── Domain/                    Core business logic & enterprise-wide rules
│   ├── Entities/              MigrationJob, MappingProfile, MappingRule
│   ├── Enums/                 MigrationStatus, DatabaseProvider, ExportMode
│   ├── Events/                Domain events
│   └── ValueObjects/          ConnectionConfig, FieldMapping
│
├── Application/               حالات الاستخدام وتنسيق العمليات
│   ├── Interfaces/            17 واجهة: IDataExtractor, IStorageService, IErpAuthService
│   ├── Services/              MigrationEngine, MappingConfigurationService, ValidationService
│   ├── DTOs/                  9 كائنات نقل بيانات
│   └── DependencyInjection    تسجيل الخدمات
│
├── Infrastructure/            تنفيذ الواجهات والاعتماديات الخارجية
│   ├── DataAccess/            LegacyDataExtractor (Dapper), DataTransformer, SchemaCacheService
│   ├── ApiIntegration/        ErpApiClient, ErpAuthService, ApiUploadService, Polly retry
│   ├── ExcelProcessing/       ExcelTemplateService, ExcelPopulator, ExcelTemplateValidator
│   ├── FileExport/            FileExportService
│   ├── Logging/               SerilogMigrationLogger
│   ├── Repositories/          MigrationJobRepository (JSON)
│   ├── Storage/               StorageService, AppSettingsService
│   └── DependencyInjection    تسجيل الخدمات
│
├── Shared/                    أدوات مشتركة وشاملات
│   ├── Exceptions/            ConnectionFailedException, MigrationException
│   ├── Helpers/               Guard, DataTableHelper
│   └── Extensions/
│
└── Wpf/                       طبقة العرض (WPF)
    ├── Views/                 12 واجهة XAML (Welcome ← Settings)
    ├── ViewModels/            14 ViewModel + ViewModelBase + RelayCommand
    ├── Services/              NavigationService, DialogService, LocalizationService
    ├── Converters/            BoolToVisibility, InverseBoolean, StatusToColor
    ├── Styles/                ModernStyles.xaml (السمة والخطوط)
    └── Resources/             ملفات RESX للترجمة
```

### تبعيات الطبقات

```
Wpf ──┬── Application ──┬── Domain
      │                  └── Shared
      │
      └── Infrastructure ──┬── Application
                           ├── Domain
                           └── Shared
```

تتجه التبعيات نحو **الداخل** — طبقة Domain لا تعتمد على أي مكتبة خارجية.

---

## سير عمل الترحيل (7 خطوات)

| الخطوة | الشاشة | الوصف |
|---|---|---|
| 0 | **الترحيب** | شاشة البداية: بداية سريعة، سجل الترحيلات الأخيرة |
| 1 | **إعداد مصدر البيانات** | إعداد اتصال بقاعدة البيانات القديمة (SQL Server / PostgreSQL) |
| 2 | **معاينة البيانات** | معاينة هيكل الجدول وعينة من البيانات |
| 3 | **تعيين الحقول** | ربط الحقول القديمة بالجديدة، ربط تلقائي، حفظ/تحميل توصيفات |
| 4 | **اختيار القالب** | اختيار قالب Excel أو تخطيه (تصدير Excel فارغ) |
| 5 | **خيارات التصدير** | اختيار طريقة التصدير: ملف محلي، رفع API، أو كلاهما |
| 6 | **تقدم الترحيل** | شريط تقدم مباشر، مؤشر المرحلة، إمكانية الإلغاء |
| 7 | **النتيجة** | ملخص: السجلات المعالجة، الفاشلة، المدة، فتح الملف الناتج |

شاشات إضافية: **سجل الترحيلات** (التاريخ), **إعدادات التخزين** (الموقع والنسخ الاحتياطي), **إعدادات التطبيق** (إعدادات API).

---

## التقنيات المستخدمة

### العرض
- **WPF** (.NET 8, `Microsoft.NET.Sdk`)
- **MVVM** مع `INotifyPropertyChanged` و `RelayCommand`
- **Microsoft.Extensions.DependencyInjection** / **Hosting** (حاوية DI)
- `LocalizeExtension` MarkupExtension مخصص لدعم الترجمة الآمنة في XAML

### الوصول للبيانات
- **Dapper** 2.1.79 — ORM خفيف لاستخراج بيانات قواعد البيانات القديمة
- **Npgsql** 8.0.6 — موصل PostgreSQL
- **Microsoft.Data.SqlClient** 6.0.1 — موصل SQL Server

### التصدير
- **ClosedXML** 0.102.3 — إنشاء ملفات Excel (.xlsx)
- **System.Net.Http** — الرفع عبر API إلى نظام Yusr

### البنية التحتية
- **Polly** 8.5.2 — سياسات إعادة المحاولة للـ HTTP
- **Serilog** 4.3.1 مع File & Console sinks — سجلات منظمة
- **System.Text.Json** — تسلسل JSON للتخزين والـ API

---

## كيفية البدء

### المتطلبات الأساسية

- [.NET 8 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)
- Visual Studio 2022 (v17.8+) مع workload **تطوير سطح المكتب بـ .NET**
- لقواعد PostgreSQL: خادم PostgreSQL قيد التشغيل مع قاعدة البيانات المستهدفة
- لقواعد SQL Server: خادم SQL Server قيد التشغيل مع قاعدة البيانات المستهدفة

### البناء والتشغيل

```bash
# استنساخ المستودع
git clone https://github.com/AbdulqaderMaofaa/MigraterApp.git
cd MigraterApp

# استعادة الحزم والبناء
dotnet restore
dotnet build --nologo

# التشغيل (اللغة الافتراضية: العربية)
dotnet run --project src/Wpf/Migrix.Wpf.csproj
```

مسار المخرجات: `src/Wpf/bin/Debug/net8.0-windows/Migrix.Wpf.exe`

### الإعدادات

يتصل التطبيق بـ:
- **Yusr ERP API** — يمكن ضبط الرابط الأساسي في `App.xaml.cs` (الافتراضي: `https://stg.api.getyusr.com`)
- **قواعد البيانات القديمة** — تُدخل في وقت التشغيل عبر شاشة إعداد مصدر البيانات

البيانات الدائمة (مهام الترحيل، الإعدادات، السجلات) تخزّن في:
```
%APPDATA%\Migrix\
```

---

## تفاصيل المشروع

### حزم NuGet الرئيسية

| الحزمة | الإصدار | الغرض |
|---|---|---|
| `Microsoft.Extensions.Hosting` | 10.0.8 | حاوية DI وإدارة دورة حياة التطبيق |
| `ClosedXML` | 0.102.3 | إنشاء ملفات Excel |
| `Dapper` | 2.1.79 | استخراج بيانات قواعد البيانات القديمة |
| `Npgsql` | 8.0.6 | الاتصال بـ PostgreSQL |
| `Microsoft.Data.SqlClient` | 6.0.1 | الاتصال بـ SQL Server |
| `Serilog` | 4.3.1 | تسجيل منظم |
| `Polly` | 8.5.2 | سياسات مرونة HTTP |
| `Microsoft.Extensions.Http` | 10.0.8 | مصنع عميل HTTP |

### الترجمة (Localization)

يستخدم التطبيق `LocalizationService` بنمط singleton مع المفهرس `this[string key]`:

- اللغة الرئيسية: **العربية** (من اليمين لليسار)
- اللغة الثانوية: **English**
- تبديل اللغة في أي وقت
- كل نصوص الواجهة مربوطة عبر `{local:Localize Key}` في XAML
- ملفات RESX (`Strings.ar.resx`, `Strings.resx`) توفر موارد إضافية

### التخزين الدائم

- مهام الترحيل تُحفظ كملفات JSON عبر `MigrationJobRepository`
- إعدادات التطبيق تُخزّن في ملف `appsettings.json` ضمن مجلد بيانات التطبيق
- سجل الترحيلات يُحتفظ به للعرض وإعادة التنفيذ

### التسجيل (Logging)

- **Serilog** يكتب إلى ملفات سجل منظمة
- موقع السجلات: `%APPDATA%\Migrix\Logs\`
- وحدة التحكم Console متاحة في بيئة التطوير

---

## إرشادات التطوير

### قواعد الترميز

- **Nullable**: مفعل على مستوى المشروع
- **ImplicitUsings**: مفعل
- **File-scoped namespaces** مستخدمة في جميع الملفات
- **Primary constructors** مستخدمة في كيانات Domain
- **`sealed`** مطبق على جميع الكلاسات غير المعدة للوراثة
- **`ICommand`** يُنفذ عبر `RelayCommand` / `DelegateCommand`

### اعتبارات المصمم (XAML Designer)

قد يظهر مصمم XAML في Visual Studio أخطاء XDG في وقت التصميم بسبب وجود `App.xaml.cs` constructor الذي يبني حاوية DI كاملة. لاستعادة عرض التصميم:

1. امسح ذاكرة التخزين المؤقتة للمصمم:
   ```powershell
   Remove-Item "$env:LOCALAPPDATA\Microsoft\VisualStudio\*\ComponentModelCache" -Recurse -Force
   ```
2. أعد تشغيل Visual Studio
3. أعد بناء الحل

---

## الترخيص

ملكي — للاستخدام الداخلي.
