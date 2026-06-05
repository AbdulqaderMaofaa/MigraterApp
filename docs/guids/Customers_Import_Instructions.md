# Bulk Customers Import Guide | دليل استيراد العملاء بشكل جماعي

This document serves as a complete bilingual (English/Arabic) user guide for importing customers in bulk using the system template.

---

## English Version / النسخة الإنجليزية

### 1. Introduction
This guide explains how to properly prepare and bulk import your customer master data using the system's Excel or CSV template. Following these guidelines ensures smooth data validation, error-free tax mapping, and successful ingestion into the system.

### 2. General Import Rules
* **Header Row:** **Row 1** must contain the column headers exactly as specified. Do not place any customer data in the first row. It is highly recommended to download the system-generated template to keep header names aligned with the importer.
* **Row-by-Row Entry:** From **Row 2 onward**, enter exactly one customer per row.
* **Multilingual Mapping:** The system automatically maps and recognizes headers in both English and Arabic, as long as the wording aligns with the generated template definitions.
* **Automated Accounting Integration:** Any General Ledger (GL) account numbers specified or assumed during bulk import are handled dynamically. The system automatically assigns the next available customer account numbers in sequence, ensuring seamless financial integration.

### 3. Column Reference & Specifications

| Column Header (Template) | Alternative Headers (EN/AR) | Description & Technical Rules | Example / Allowed Values |
| :--- | :--- | :--- | :--- |
| **`nameAr`** | Arabic Name, الاسم العربي, اسم العميل | **Required.** Customer name in Arabic as it should appear across screens and official documents. | `شركة المدار للتجارة` |
| **`nameEn`** | English Name, Name EN | *Optional.* English name for reports, invoices, and bilingual user interfaces. | `Al Madar Trading Co.` |
| **`currencyCode`** | Currency, رمز العملة, CurrencyId | Customer currency as an ISO code. Case-insensitive. If left empty or invalid, the system defaults to the company's base currency. | `SAR` |
| **`nationalId`** | National ID, الهوية الوطنية, رقم الهوية | *Optional.* National or residency ID consisting of digits only. If shorter than 10 digits, the system automatically pads it with leading zeros. | `1029384756` |
| **`countryCode`** | Country, Country Code, الدولة, رمز الدولة | *Optional.* Two-letter country ISO code. Defaults to `SA` if left empty. | `SA` |
| **`phone`** | Mobile, الجوال, رقم الهاتف | *Optional.* Contact phone or mobile number for internal reference and messaging. | `500000001` |
| **`email`** | Email, البريد الإلكتروني | *Optional.* Valid email address for sending electronic invoices and statements. | `accounts@almadar.sa` |
| **`groupVatNumber`** | Group VAT Number, الرقم الضريبي للمجموعة | *Optional.* Tax group registration number if the customer belongs to a corporate tax group. | `399999999999999` |
| **`vatRegistrationNumber`** | VAT Number, الرقم الضريبي | *Optional.* Standard 15-digit VAT registration number for B2B electronic invoicing compliance. | `310000000000003` |
| **`vatRegistrationName`** | VAT Registration Name, الاسم الضريبي المسجل | *Optional.* Official company name as registered on the VAT certificate. | `شركة المدار للتجارة` |
| **`commercialRegistrationNumber`** | CR Number, رقم السجل التجاري | *Optional.* Official Commercial Registration number issued by the Ministry of Commerce. | `1010123456` |
| **`commercialRegistrationName`** | CR Name, اسم السجل التجاري | *Optional.* Official trade name associated with the Commercial Registration. | `شركة المدار للتجارة` |
| **`region`** | Region, المنطقة | *Optional.* Geographical region or province for address grouping. | `الرياض` |
| **`city`** | City Name, المدينة | *Optional.* City name for delivery and tax location mapping. | `الرياض` |
| **`street`** | Street Name, الشارع | *Optional.* Primary street name or address line 1. | `طريق الملك فهد` |
| **`additionalStreet`** | Additional Street, Street2, Address 2, عنوان إضافي | *Optional.* Secondary address line or descriptive landmarks. | `حي العليا` |
| **`district`** | District, Neighborhood, الحي | *Optional.* District or neighborhood name, stored as a city subdivision. | `العليا` |
| **`postalCode`** | Zip, ZIP Code, الرمز البريدي | *Optional.* Standard postal code or ZIP code. | `12214` |
| **`buildingNumber`** | Building No, رقم المبنى | *Optional.* The official building number (usually 4 digits) within National Address. | `1234` |
| **`plotIdentification`** | Apartment, Unit, الشقة, رقم الشقة | *Optional.* Additional sub-premises details, such as unit, plot, or apartment number. | `12` |
| **`note`** | Notes, Remarks, ملاحظات | *Optional.* Free-text area for any customer-specific remarks, terms, or conditions. | `عميل جملة - دفع آجل` |

### 4. Critical Rules & Validation Notes
1. **Mandatory Identity:** The Arabic name (`nameAr`) is strictly required for every customer record.
2. **Uniqueness Constraints:** To prevent record duplication, the system rejects an import row if the **Arabic name**, **English name** (when provided), **National ID**, or **VAT Registration Number** already exists for another customer.
3. **Strict Formats:**
   * **National ID:** Must contain digits only.
   * **Country Code:** Must strictly be a two-letter ISO code (e.g., `SA`, `AE`).
   * **Currency Code:** Must be a valid 3-letter system-recognized currency code (e.g., `SAR`, `USD`).
4. **GL Account Assignment:** Do not rely on importing specific internal GL codes for customer ledgers; the system sequentializes accounts automatically post-import.
5. **System Boundaries:** Completely blank rows are automatically skipped. The maximum row count per import sheet is governed by the active tenant subscription plan boundaries.

---

## العربية / Arabic Version

### 1. مقدمة
يوضح هذا الدليل الإرشادات الكاملة لكيفية إعداد وتجهيز ملفات بيانات العملاء لاستيرادها بشكل جماعي وسلس باستخدام نموذج النظام (Excel أو CSV). يضمن اتباع هذه الإرشادات نجاح عمليات التحقق من صحة البيانات، وتوافق الربط الضريبي، وتلافي الأخطاء أثناء الرفع.

### 2. القواعد العامة للاستيراد
* **سطر العناوين (الهيدر):** يجب أن يحتوي **السطر الأول** حصراً على عناوين الأعمدة. يمنع وضع أي بيانات عملاء في السطر الأول. يوصى بشدة بتحميل النموذج الجاهز من النظام لضمان بقاء أسماء الأعمدة متوافقة تماماً مع محرك الاستيراد.
* **إدخال البيانات سطر بسطر:** بدءاً من **السطر الثاني فصاعداً**، يتم إدخال بيانات عميل واحد فقط في كل صف.
* **دعم ثنائي اللغة:** يتعرف النظام تلقائياً على العناوين سواء كانت مكتوبة باللغة العربية أو الإنجليزية، بشرط مطابقتها للمصطلحات النصية المعتمدة في النموذج.
* **التكامل المالي التلقائي:** لا يتم الاعتماد على أرقام الحسابات المكتوبة في الملف كأرقام نهائية في الأستاذ العام؛ حيث يقوم النظام تلقائياً بتوليد وتخصيص الرقم المحاسبي المتاح التالي في دليل الحسابات لـحسابات العملاء بالتسلسل.

### 3. مرجع وتفاصيل الأعمدة

| عنوان العمود (في النموذج) | العناوين البديلة المقبولة (عربي/إنجليزي) | الوصف الشامل والقواعد التقنية للحقل | مثال / القيم المتاحة |
| :--- | :--- | :--- | :--- |
| **`nameAr`** | الاسم العربي, اسم العميل, Arabic Name | **حقل مطلوب.** اسم العميل باللغة العربية تماماً كما يجب أن يظهر في شاشات النظام والمستندات الرسمية. | `شركة المدار للتجارة` |
| **`nameEn`** | English Name, Name EN | *اختياري.* اسم العميل باللغة الإنجليزية للتقارير، الفواتير، والواجهات ثنائية اللغة. | `Al Madar Trading Co.` |
| **`currencyCode`** | رمز العملة, العملة, Currency, CurrencyId | عملة العميل كرمز دولي ISO (لا تهم حالة الأحرف). إذا ترك فارغاً، يتم اعتماد العملة الافتراضية للشركة تلقائياً. | `SAR` |
| **`nationalId`** | الهوية الوطنية, رقم الهوية, National ID | *اختياري.* رقم الهوية الوطنية أو الإقامة ويجب أن يتكون من أرقام فقط. إذا قل عن 10 أرقام، يقوم النظام بإضافة أصفار من اليسار تلقائياً. | `1029384756` |
| **`countryCode`** | رمز الدولة, الدولة, Country, Country Code | *اختياري.* رمز الدولة المكون من حرفين. في حال تركه فارغاً، يفترض النظام تلقائياً أنها `SA`. | `SA` |
| **`phone`** | الجوال, رقم الهاتف, Mobile | *اختياري.* رقم الهاتف أو الجوال الخاص بالعميل للمرجعية والتواصل. | `500000001` |
| **`email`** | البريد الإلكتروني, Email | *اختياري.* بريد إلكتروني صحيح لإرسال الفواتير الإلكترونية وكشوفات الحساب. | `accounts@almadar.sa` |
| **`groupVatNumber`** | الرقم الضريبي للمجموعة, Group VAT Number | *اختياري.* الرقم الضريبي الخاص بالمجموعة الضريبية في حال كان العميل ينتمي لمجموعة شركات. | `399999999999999` |
| **`vatRegistrationNumber`** | الرقم الضريبي, VAT Number | *اختياري.* الرقم الضريبي القياسي المكون من 15 رقماً لغايات الفوترة الإلكترونية (B2B). | `310000000000003` |
| **`vatRegistrationName`** | الاسم الضريبي المسجل, VAT Registration Name | *اختياري.* الاسم الرسمي للمنشأة كما هو مسجل في شهادة ضريبة القيمة المضافة. | `شركة المدار للتجارة` |
| **`commercialRegistrationNumber`** | رقم السجل التجاري, CR Number | *اختياري.* رقم السجل التجاري الرسمي للمنشأة الصادر من وزارة التجارة. | `1010123456` |
| **`commercialRegistrationName`** | اسم السجل التجاري, CR Name | *اختياري.* الاسم التجاري الرسمي المرتبط برقم السجل التجاري. | `شركة المدار للتجارة` |
| **`region`** | المنطقة, Region | *اختياري.* المنطقة الجغرافية أو المقاطعة لتصنيف العناوين. | `الرياض` |
| **`city`** | المدينة, City Name | *اختياري.* اسم المدينة لخرائط التوصيل وتحديد النطاق الضريبي. | `الرياض` |
| **`street`** | الشارع, Street Name | *اختياري.* اسم الشارع الرئيسي أو خانة العنوان الأولى. | `طريق الملك فهد` |
| **`additionalStreet`** | عنوان إضافي, Additional Street, Street2 | *اختياري.* سطر العنوان الثاني أو علامات مميزة للموقع. | `حي العليا` |
| **`district`** | الحي, District, Neighborhood | *اختياري.* اسم الحي أو النطاق، ويتم حفظه كتقسيم فرعي للمدينة. | `العليا` |
| **`postalCode`** | الرمز البريدي, Zip, ZIP Code | *اختياري.* الرمز البريدي القياسي للموقع. | `12214` |
| **`buildingNumber`** | رقم المبنى, Building No | *اختياري.* رقم المبنى المكون عادة من 4 أرقام حسب العنوان الوطني. | `1234` |
| **`plotIdentification`** | الشقة, رقم الشقة, Apartment, Unit | *اختياري.* تفاصيل العقار الإضافية كقم الشقة أو الوحدة أو رقم قطعة الأرض. | `12` |
| **`note`** | ملاحظات, Notes, Remarks | *اختياري.* مساحة نصية حرة لكتابة أي ملاحظات، شروط، أو تفاصيل خاصة بالعميل. | `عميل جملة - دفع آجل` |

### 4. ملاحظات هامة وقواعد التحقق من صحة البيانات
1. **الاسم العربي إلزامي:** يُعد حقل الاسم باللغة العربية (`nameAr`) متطلباً إجبارياً لإنشاء أي بطاقة عميل في النظام.
2. **شروط منع التكرار والفرادة:** يرفض النظام استيراد السطر بالكامل إذا كان **الاسم العربي**، أو **الاسم الإنجليزي** (في حال إدخاله)، أو **رقم الهوية الوطنية**، أو **الرقم الضريبي** موجوداً مسبقاً لعميل آخر في النظام.
3. **الصيغ والترميز الصارم:**
   * **رقم الهوية:** يجب أن يتكون من أرقام فقط (بدون مسافات أو رموز).
   * **رمز الدولة:** يجب أن يتكون من حرفين فقط (مثل `SA` أو `AE`).
   * **رمز العملة:** يجب أن يطابق أحد رموز العملات المعتمدة دولياً ومحلياً (مثل `SAR`, `USD`).
4. **توليد الحسابات المحاسبية:** لا يحافظ النظام على أرقام الحسابات اليدوية المرفقة للعملاء، بل يقوم بربطهم آلياً بحسابات الأستاذ العام المتسلسلة المتاحة.
5. **استبعاد الصفوف والحدود:** يتم تخطي الصفوف الفارغة بالكامل بشكل آلي، وتخضع السعة القصوى لعدد الأسطر المرفوعة لباقة اشتراك المنشأة النشطة في النظام.
