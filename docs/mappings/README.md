# Migrix — Mapping البيانات الأساسية (NS20251 → Yusr)

توليد **ملفات Excel فقط** للاستيراد اليدوي في Yusr. أسماء الأعمدة مطابقة لـ [`docs/guids/`](../guids/) (camelCase).

## المراجع الرسمية

| الكيان | الدليل |
|--------|--------|
| دليل الحسابات | [`COA-Import-Guide.md`](../guids/COA-Import-Guide.md) |
| العملاء | [`Customers_Import_Instructions.md`](../guids/Customers_Import_Instructions.md) |
| الموردين | [`Vendors_Import_Instructions.md`](../guids/Vendors_Import_Instructions.md) |
| المنتجات | [`Products_Import_Instructions.md`](../guids/Products_Import_Instructions.md) |
| المخزون الافتتاحي | [`Opening_Inventory_Import_Instructions.md`](../guids/Opening_Inventory_Import_Instructions.md) |
| الأرصدة الافتتاحية | [`OpeningBalance_Import_Instructions.md`](../guids/OpeningBalance_Import_Instructions.md) |

## سير العمل

1. تنفيذ [`docs/old-tables-script.sql`](../old-tables-script.sql) على `NS20251`
2. Migrix → الاتصال بـ `NS20251` → يعرض **Views `vw_Migrix_*` فقط** (ليس كل الجداول)
3. اختيار Profile / View → **حفظ Excel محلياً** (`LocalFile`) أو **توليد الكل** دفعة واحدة
4. استيراد كل ملف يدوياً في Yusr بالترتيب أدناه

## ترتيب التوليد والاستيراد

| # | Profile | View | دليل |
|---|---------|------|------|
| 1 | `01-gl-account-chart.json` | `vw_Migrix_GlAccounts` | COA |
| 2 | `05-warehouses.json` | `vw_Migrix_Warehouses` | — |
| 3 | `06-customers.json` | `vw_Migrix_Customers` | Customers |
| 4 | `07-vendors.json` | `vw_Migrix_Vendors` | Vendors |
| 5 | `09-branches-reference.json` | `vw_Migrix_Branches` | يدوي (بدون قالب) |
| 6 | `08-products-bundle.json` | `vw_Migrix_Products` | Products |
| 7 | `10-opening-inventory.json` | `vw_Migrix_OpeningInventory` | Opening Inventory |

### ملفات اختيارية

| Profile | View | ملاحظة |
|---------|------|--------|
| `02-tax-categories.json` | `vw_Migrix_TaxCategories` | المنتجات تربط الضريبة تلقائياً |
| `03-units.json` | `vw_Migrix_Units` | المنتجات تربط الوحدة تلقائياً |
| `04-product-groups.json` | `vw_Migrix_ProductGroups` | المنتجات تربط المجموعة تلقائياً |

## استراتيجية المنتجات (find-or-create بالاسم)

حسب [`Products_Import_Instructions.md`](../guids/Products_Import_Instructions.md):

| عمود Excel | الربط |
|------------|-------|
| `groupName` | مجموعة المنتج — يُنشأ إن لم يوجد، أو يُستخدم الموجود **بنفس الاسم** |
| `taxCategoryName` + `taxCategoryCode` + `taxRate` | تصنيف الضريبة — find-or-create |
| `unitNameAr` | وحدة القياس — find-or-create بالاسم العربي |
| `salesPrice` | سعر البيع (صف لكل وحدة × سعر) |

قاعدة الصف: **(منتج × وحدة × سعر)** — نفس `code` يتكرر لعدة وحدات/أسعار.

> **المستودعات:** `storeName` في المخزون الافتتاحي يجب أن يطابق `nameAr` في ملف المستودعات.

> **دليل الحسابات:** حقلا `group` و `classification` إلزاميان — القيم الافتراضية من Legacy (`A_GROUPING` / `CLASS_NO`) قد تحتاج مراجعة في Excel قبل الاستيراد.

## عناوين الأعمدة

ملفات `template-columns/*.txt` مستخرجة من `docs/guids`. يجب أن يطابق صف الرأس في Excel المُولَّد هذه العناوين **حرفياً** (camelCase).

## التحميل التلقائي

Profiles تُحمَّل من `SeedData/Mappings/` أو `docs/mappings/` عند أول تشغيل إذا لم يكن Profile بنفس الاسم موجوداً.

**تحديث Profile:** احذف النسخة القديمة من `%LocalAppData%/Migrix/Profiles` لإعادة تحميل البذور.

## SQL Views

| View | المصدر |
|------|--------|
| `vw_Migrix_GlAccounts` | `NS_GL_ACCOUNT` |
| `vw_Migrix_Customers` | `NS_AR_CUSTOMER` |
| `vw_Migrix_Vendors` | `NS_AP_V_DETAILS` |
| `vw_Migrix_Products` | 8 جداول (منتجات + وحدات + أسعار + ضريبة + مخزون) |
| `vw_Migrix_OpeningInventory` | `NS_INV_ITM_WCODE` + مستودعات + باركود |
