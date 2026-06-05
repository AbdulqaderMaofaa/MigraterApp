using System.ComponentModel;
using System.Globalization;
using System.Windows.Input;

namespace Migrix.Wpf.Services
{
    public sealed class LocalizationService : INotifyPropertyChanged
    {
        private static readonly Lazy<LocalizationService> _instance = new(() => new LocalizationService());
        public static LocalizationService Instance => _instance.Value;

        private Dictionary<string, string> _currentDictionary = null!;
        private bool _isArabic = true;

        private static readonly Dictionary<string, string> Arabic = new()
        {
            ["AppTitle"] = "Migrix",
            ["AppSubtitle"] = "أداة ترحيل قواعد البيانات القديمة",
            ["StepNavTitle"] = "خطوات الترحيل",
            ["StatusReady"] = "جاهز",
            ["Language"] = "English",
            ["StepConnection"] = "الاتصال",
            ["StepPreview"] = "معاينة",
            ["StepMapping"] = "الربط",
            ["StepTemplate"] = "القالب",
            ["StepExport"] = "التصدير",
            ["StepMigration"] = "الترحيل",
            ["StepResult"] = "النتيجة",
            ["WelcomeTitle"] = "مرحباً بك في Migrix",
            ["WelcomeSubtitle"] = "أداة ترحيل البيانات من قواعد البيانات القديمة إلى الأنظمة الحديثة",
            ["QuickStart"] = "بداية سريعة",
            ["QuickStartSteps"] = "1. الاتصال بقاعدة البيانات\n2. اختيار الجدول\n3. تعيين الحقول\n4. اختيار القالب\n5. بدء الترحيل",
            ["StartNewMigration"] = "بدء ترحيل جديد",
            ["ContinuePreviousJob"] = "متابعة مهمة سابقة",
            ["ViewLogs"] = "عرض السجلات",
            ["DsTitle"] = "إعداد مصدر البيانات",
            ["DsSubtitle"] = "أدخل معلومات الاتصال بقاعدة البيانات القديمة",
            ["DsServer"] = "الخادم:",
            ["DsDatabase"] = "قاعدة البيانات:",
            ["DsUseWindowsAuth"] = "استخدام مصادقة Windows",
            ["DsUserId"] = "اسم المستخدم:",
            ["DsPassword"] = "كلمة المرور:",
            ["DsTestConnection"] = "اختبار الاتصال",
            ["DsSelectTable"] = "اختر جدولاً:",
            ["DsNext"] = "التالي",
            ["DpTitle"] = "معاينة البيانات",
            ["DpSubtitle"] = "معاينة البيانات من الجدول المحدد",
            ["DpRecords"] = "إجمالي السجلات: {0}",
            ["DpRefresh"] = "تحديث",
            ["DpBack"] = "السابق",
            ["DpNext"] = "التالي",
            ["McTitle"] = "تعيين الحقول",
            ["McSubtitle"] = "طابق الحقول القديمة مع الحقول الجديدة",
            ["McAutoMap"] = "ربط تلقائي",
            ["McAddMapping"] = "إضافة ربط",
            ["McRemove"] = "حذف",
            ["McSourceField"] = "الحقل القديم",
            ["McTargetField"] = "الحقل الجديد",
            ["McDataType"] = "نوع البيانات",
            ["McRequired"] = "مطلوب",
            ["McDefault"] = "القيمة الافتراضية",
            ["McBack"] = "السابق",
            ["McSaveProfile"] = "حفظ التوصيف",
            ["McNext"] = "التالي",
            ["TsTitle"] = "اختيار القالب",
            ["TsSubtitle"] = "اختر قالب Excel للتصدير",
            ["TsRefreshTemplates"] = "تحديث القوالب",
            ["TsLoadFromFile"] = "تحميل من ملف",
            ["TsName"] = "الاسم",
            ["TsVersion"] = "الإصدار",
            ["TsDescription"] = "الوصف",
            ["TsDownloadTemplate"] = "تحميل القالب",
            ["TsSkipTemplate"] = "تخطي القالب (إنشاء إكسل فارغ)",
            ["TsBack"] = "السابق",
            ["TsNext"] = "التالي",
            ["EoTitle"] = "خيارات التصدير",
            ["EoSubtitle"] = "اختر طريقة تصدير البيانات",
            ["EoLocalFile"] = "ملف محلي",
            ["EoApiUpload"] = "رفع عبر API",
            ["EoBoth"] = "كلاهما",
            ["EoExportMode"] = "طريقة التصدير:",
            ["EoApiConnection"] = "الاتصال بنظام Yusr",
            ["EoApiUser"] = "البريد الإلكتروني:",
            ["EoApiPassword"] = "كلمة المرور:",
            ["EoSignIn"] = "تسجيل الدخول",
            ["EoSignOut"] = "تسجيل الخروج",
            ["EoApiConnected"] = "متصل",
            ["EoApiNotConnected"] = "غير متصل",
            ["EoOutputDir"] = "مجلد الإخراج:",
            ["EoApiUrl"] = "رابط API:",
            ["EoBack"] = "السابق",
            ["EoStartMigration"] = "بدء الترحيل",
            ["MpTitle"] = "تقدم الترحيل",
            ["MpStage"] = "المرحلة: {0}",
            ["MpRecords"] = "تمت معالجة {0} من {1} سجل",
            ["MpCancel"] = "إلغاء",
            ["MrTitle"] = "نتيجة الترحيل",
            ["MrTotalRecords"] = "إجمالي السجلات: {0}",
            ["MrProcessed"] = "تمت المعالجة: {0}",
            ["MrFailed"] = "فشل: {0}",
            ["MrDuration"] = "المدة: {0}",
            ["MrOpenFile"] = "فتح الملف",
            ["MrStartNew"] = "بدء ترحيل جديد",
            ["MrClose"] = "إغلاق",
            ["IhTitle"] = "سجل الترحيلات",
            ["IhSubtitle"] = "عرض سجل عمليات الترحيل السابقة",
            ["IhDate"] = "التاريخ",
            ["IhTable"] = "الجدول",
            ["IhTemplate"] = "القالب",
            ["IhRecords"] = "السجلات",
            ["IhFailed"] = "الفاشلة",
            ["IhStatus"] = "الحالة",
            ["IhExport"] = "تصدير",
            ["IhBack"] = "السابق",
            ["IhRefresh"] = "تحديث",
            ["IhClearAll"] = "مسح الكل",
            ["SsTitle"] = "إعدادات التخزين",
            ["SsSubtitle"] = "إدارة موقع تخزين الملفات والإعدادات",
            ["SsCurrentLocation"] = "الموقع الحالي:",
            ["SsOpenFolder"] = "فتح المجلد",
            ["SsStorageMode"] = "وضع التخزين:",
            ["SsDefaultLocation"] = "الموقع الافتراضي",
            ["SsCustomLocation"] = "موقع مخصص",
            ["SsBrowse"] = "تصفح",
            ["SsApplyCustom"] = "تطبيق",
            ["SsDataManagement"] = "إدارة البيانات:",
            ["SsCreateBackup"] = "إنشاء نسخة احتياطية",
            ["SsRestoreBackup"] = "استعادة نسخة",
            ["SsRefresh"] = "تحديث",
            ["SsResetDefault"] = "إعادة تعيين",
            ["SsStorageInfo"] = "معلومات التخزين:",
            ["SsBack"] = "السابق",
            ["TestingConnection"] = "جارٍ اختبار الاتصال...",
            ["ConnectionSuccess"] = "تم الاتصال بنجاح",
            ["ConnectionFailed"] = "فشل الاتصال",
            ["LoadingTables"] = "جارٍ تحميل الجداول...",
            ["TablesFound"] = "تم العثور على {0} جدول",
            ["LoadingPreview"] = "جارٍ تحميل المعاينة...",
            ["PreviewLoaded"] = "تم تحميل {0} سجل (الإجمالي: {1})",
            ["NoTableSelected"] = "لم يتم اختيار جدول",
            ["StepProgress"] = "الخطوة {0} من {1}",
            ["NoResumableJob"] = "لا توجد مهمة ترحيل قابلة للاستئناف.",
            ["JobResumed"] = "تم استئناف آخر مهمة ترحيل.",
            ["PreviewFailed"] = "فشلت المعاينة",
            ["DsTrustServerCertificate"] = "الثقة بشهادة الخادم (SQL Server)",
            ["OutputDirectoryRequired"] = "يرجى تحديد مجلد الإخراج للتصدير المحلي.",
            ["ApiHealthOk"] = "واجهة Yusr API متاحة",
            ["ApiHealthFailed"] = "واجهة Yusr API غير متاحة",
            ["StTitle"] = "إعدادات التطبيق",
            ["StSubtitle"] = "تكوين الاتصال بنظام Yusr وإعدادات التصدير الافتراضية",
            ["StApiSection"] = "إعدادات API",
            ["StApiUrl"] = "رابط API:",
            ["StApiUser"] = "البريد الإلكتروني:",
            ["StApiPassword"] = "كلمة المرور:",
            ["StTestConnection"] = "اختبار الاتصال",
            ["StOutputSection"] = "إعدادات التصدير",
            ["StOutputDir"] = "مجلد الإخراج الافتراضي:",
            ["StSave"] = "حفظ الإعدادات",
            ["StBack"] = "عودة",
            ["Settings"] = "الإعدادات",
            ["RecentActivity"] = "آخر النشاطات",
            ["RecentActivitySubtitle"] = "عمليات الترحيل الأخيرة",
            ["RecentActivityTable"] = "الجدول",
            ["RecentActivityDate"] = "التاريخ",
            ["RecentActivityRecords"] = "السجلات",
            ["RecentActivityStatus"] = "الحالة",
            ["ViewAll"] = "عرض الكل",
            ["Delete"] = "حذف",
            ["ErpModule"] = "الوحدة",
            ["ProfileName"] = "اسم التوصيف",
            ["Server"] = "الخادم",
            ["Database"] = "قاعدة البيانات",
        };

        private static readonly Dictionary<string, string> English = new()
        {
            ["AppTitle"] = "Migrix",
            ["AppSubtitle"] = "Legacy Database Migration Tool",
            ["StepNavTitle"] = "Migration Steps",
            ["StatusReady"] = "Ready",
            ["Language"] = "العربية",
            ["StepConnection"] = "Connection",
            ["StepPreview"] = "Preview",
            ["StepMapping"] = "Mapping",
            ["StepTemplate"] = "Template",
            ["StepExport"] = "Export",
            ["StepMigration"] = "Migration",
            ["StepResult"] = "Result",
            ["WelcomeTitle"] = "Welcome to Migrix",
            ["WelcomeSubtitle"] = "Migrate data from legacy databases to modern systems",
            ["QuickStart"] = "Quick Start",
            ["QuickStartSteps"] = "1. Connect to database\n2. Select table\n3. Map fields\n4. Choose template\n5. Start migration",
            ["StartNewMigration"] = "Start New Migration",
            ["ContinuePreviousJob"] = "Continue Previous Job",
            ["ViewLogs"] = "View Logs",
            ["DsTitle"] = "Data Source Configuration",
            ["DsSubtitle"] = "Enter legacy database connection details",
            ["DsServer"] = "Server:",
            ["DsDatabase"] = "Database:",
            ["DsUseWindowsAuth"] = "Use Windows Authentication",
            ["DsUserId"] = "User ID:",
            ["DsPassword"] = "Password:",
            ["DsTestConnection"] = "Test Connection",
            ["DsSelectTable"] = "Select Table:",
            ["DsNext"] = "Next",
            ["DpTitle"] = "Data Preview",
            ["DpSubtitle"] = "Preview data from the selected table",
            ["DpRecords"] = "Total Records: {0}",
            ["DpRefresh"] = "Refresh",
            ["DpBack"] = "Back",
            ["DpNext"] = "Next",
            ["McTitle"] = "Field Mapping",
            ["McSubtitle"] = "Map legacy fields to target fields",
            ["McAutoMap"] = "Auto Map",
            ["McAddMapping"] = "Add Mapping",
            ["McRemove"] = "Remove",
            ["McSourceField"] = "Source Field",
            ["McTargetField"] = "Target Field",
            ["McDataType"] = "Data Type",
            ["McRequired"] = "Required",
            ["McDefault"] = "Default Value",
            ["McBack"] = "Back",
            ["McSaveProfile"] = "Save Profile",
            ["McNext"] = "Next",
            ["TsTitle"] = "Template Selection",
            ["TsSubtitle"] = "Select Excel template for export",
            ["TsRefreshTemplates"] = "Refresh Templates",
            ["TsLoadFromFile"] = "Load from File",
            ["TsName"] = "Name",
            ["TsVersion"] = "Version",
            ["TsDescription"] = "Description",
            ["TsDownloadTemplate"] = "Download Template",
            ["TsSkipTemplate"] = "Skip Template (Generate Blank Excel)",
            ["TsBack"] = "Back",
            ["TsNext"] = "Next",
            ["EoTitle"] = "Export Options",
            ["EoSubtitle"] = "Choose data export method",
            ["EoLocalFile"] = "Local File",
            ["EoApiUpload"] = "API Upload",
            ["EoBoth"] = "Both",
            ["EoExportMode"] = "Export Mode:",
            ["EoApiConnection"] = "Yusr API Connection",
            ["EoApiUser"] = "Email:",
            ["EoApiPassword"] = "Password:",
            ["EoSignIn"] = "Sign In",
            ["EoSignOut"] = "Sign Out",
            ["EoApiConnected"] = "Connected",
            ["EoApiNotConnected"] = "Not Connected",
            ["EoOutputDir"] = "Output Directory:",
            ["EoApiUrl"] = "API URL:",
            ["EoBack"] = "Back",
            ["EoStartMigration"] = "Start Migration",
            ["MpTitle"] = "Migration Progress",
            ["MpStage"] = "Stage: {0}",
            ["MpRecords"] = "Processed {0} of {1} records",
            ["MpCancel"] = "Cancel",
            ["MrTitle"] = "Migration Result",
            ["MrTotalRecords"] = "Total Records: {0}",
            ["MrProcessed"] = "Processed: {0}",
            ["MrFailed"] = "Failed: {0}",
            ["MrDuration"] = "Duration: {0}",
            ["MrOpenFile"] = "Open File",
            ["MrStartNew"] = "Start New",
            ["MrClose"] = "Close",
            ["IhTitle"] = "Import History",
            ["IhSubtitle"] = "View migration history",
            ["IhDate"] = "Date",
            ["IhTable"] = "Table",
            ["IhTemplate"] = "Template",
            ["IhRecords"] = "Records",
            ["IhFailed"] = "Failed",
            ["IhStatus"] = "Status",
            ["IhExport"] = "Export",
            ["IhBack"] = "Back",
            ["IhRefresh"] = "Refresh",
            ["IhClearAll"] = "Clear All",
            ["SsTitle"] = "Storage Settings",
            ["SsSubtitle"] = "Manage file storage location and settings",
            ["SsCurrentLocation"] = "Current Location:",
            ["SsOpenFolder"] = "Open Folder",
            ["SsStorageMode"] = "Storage Mode:",
            ["SsDefaultLocation"] = "Default Location",
            ["SsCustomLocation"] = "Custom Location",
            ["SsBrowse"] = "Browse",
            ["SsApplyCustom"] = "Apply",
            ["SsDataManagement"] = "Data Management:",
            ["SsCreateBackup"] = "Create Backup",
            ["SsRestoreBackup"] = "Restore Backup",
            ["SsRefresh"] = "Refresh",
            ["SsResetDefault"] = "Reset to Default",
            ["SsStorageInfo"] = "Storage Info:",
            ["SsBack"] = "Back",
            ["TestingConnection"] = "Testing connection...",
            ["ConnectionSuccess"] = "Connection successful",
            ["ConnectionFailed"] = "Connection failed",
            ["LoadingTables"] = "Loading tables...",
            ["TablesFound"] = "{0} tables found",
            ["LoadingPreview"] = "Loading preview...",
            ["PreviewLoaded"] = "{0} records loaded (total: {1})",
            ["NoTableSelected"] = "No table selected",
            ["StepProgress"] = "Step {0} of {1}",
            ["NoResumableJob"] = "No resumable migration job found.",
            ["JobResumed"] = "Latest migration job resumed.",
            ["PreviewFailed"] = "Preview failed",
            ["DsTrustServerCertificate"] = "Trust server certificate (SQL Server)",
            ["OutputDirectoryRequired"] = "Please select an output directory for local export.",
            ["ApiHealthOk"] = "Yusr API is available",
            ["ApiHealthFailed"] = "Yusr API is unavailable",
            ["StTitle"] = "Application Settings",
            ["StSubtitle"] = "Configure Yusr API connection and default export settings",
            ["StApiSection"] = "API Settings",
            ["StApiUrl"] = "API URL:",
            ["StApiUser"] = "Email:",
            ["StApiPassword"] = "Password:",
            ["StTestConnection"] = "Test Connection",
            ["StOutputSection"] = "Export Settings",
            ["StOutputDir"] = "Default Output Directory:",
            ["StSave"] = "Save Settings",
            ["StBack"] = "Back",
            ["Settings"] = "Settings",
            ["RecentActivity"] = "Recent Activity",
            ["RecentActivitySubtitle"] = "Recent migration operations",
            ["RecentActivityTable"] = "Table",
            ["RecentActivityDate"] = "Date",
            ["RecentActivityRecords"] = "Records",
            ["RecentActivityStatus"] = "Status",
            ["ViewAll"] = "View All",
            ["Delete"] = "Delete",
            ["ErpModule"] = "Module",
            ["ProfileName"] = "Profile Name",
            ["Server"] = "Server",
            ["Database"] = "Database",
        };

        public bool IsArabic => _isArabic;
        public string LanguageLabel => _isArabic ? "English" : "العربية";
        public bool IsRtl => _isArabic;

        public string this[string key]
        {
            get
            {
                if (_currentDictionary == null)
                    return key;
                return _currentDictionary.TryGetValue(key, out var v) ? v : key;
            }
        }

        public ICommand ToggleLanguageCommand { get; }

        public LocalizationService()
        {
            _currentDictionary = Arabic;
            ToggleLanguageCommand = new DelegateCommand(_ => ToggleLanguage());
        }

        public void SetLanguage(string cultureName)
        {
            _isArabic = cultureName.StartsWith("ar", StringComparison.OrdinalIgnoreCase);
            _currentDictionary = _isArabic ? Arabic : English;
            CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo(cultureName);
            CultureInfo.DefaultThreadCurrentCulture = new CultureInfo(cultureName);
            RaiseAllProperties();
        }

        public void ToggleLanguage()
        {
            SetLanguage(_isArabic ? "en-US" : "ar-SA");
        }

        private void RaiseAllProperties()
        {
            OnPropertyChanged(nameof(IsArabic));
            OnPropertyChanged(nameof(LanguageLabel));
            OnPropertyChanged(nameof(IsRtl));
            OnPropertyChanged(null);
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged(string? propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        private sealed class DelegateCommand(Action<object?> execute, Func<object?, bool>? canExecute = null) : ICommand
        {
#pragma warning disable CS0067
            public event EventHandler? CanExecuteChanged;
#pragma warning restore CS0067
            public bool CanExecute(object? parameter) => canExecute?.Invoke(parameter) ?? true;
            public void Execute(object? parameter) => execute(parameter);
        }
    }
}