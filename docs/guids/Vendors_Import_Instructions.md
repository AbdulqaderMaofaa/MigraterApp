# Bulk Vendors Import Guide | دليل استيراد الموردين بشكل جماعي

This document serves as a complete bilingual (English/Arabic) user guide for importing vendors (suppliers) in bulk using the system template.

---

## English Version / النسخة الإنجليزية

### 1. Introduction
This guide provides explicit requirements and instructions on how to prepare and bulk import your vendor master data using the "Vendors_template.xlsx" template. Following these specifications ensures accurate vendor mapping, compliance with tax regulations, and error-free integration into the system.

### 2. General Import Rules
* **Header Row:** **Row 1** must contain the column headers exactly as specified in "Vendors_template.xlsx". Do not place any raw vendor records in the first row.
* **Row-by-Row Entry:** From **Row 2 onward**, enter exactly one vendor record per row.
* **Multilingual Header Support:** The system automatically maps and resolves headers in both English and Arabic, provided the text aligns with the pre-defined system template terms.
* **Automated Accounting Integration:** Financial ledgers are sequentialized automatically. The system will dynamically assign the next available supplier/vendor account number in your Chart of Accounts upon import.

### 3. Column Reference & Specifications

| Column Header (Template) | Alternative Headers (EN/AR) | Description & Technical Specifications | Example / Allowed Values |
| :--- | :--- | :--- | :--- |
| **`nameAr`** | Arabic Name, الاسم العربي, اسم المورد | **Required.** The vendor's official trade name in Arabic as it will appear on purchase orders and financial reports. | `شركة التوريدات العالمية` |
| **`nameEn`** | English Name, Name EN, الاسم الإنجليزي | *Optional.* The vendor's name in English for bilingual interfaces, international transactions, and reporting. | `Global Supplies Co.` |
| **`currencyCode`** | Currency, رمز العملة, CurrencyId | The default transaction currency for this vendor as a 3-letter ISO code. System defaults to company base currency if left blank. | `SAR` |
| **`vatRegistrationNumber`** | VAT Number, الرقم الضريبي, المورد الضريبي | *Optional.* The vendor's official 15-digit VAT registration number, critical for compliance and input tax deduction. | `310000000000003` |
| **`vatRegistrationName`** | VAT Registration Name, الاسم الضريبي المسجل | *Optional.* Official company name exactly as printed on the vendor's VAT registration certificate. | `شركة التوريدات العالمية` |
| **`commercialRegistrationNumber`** | CR Number, رقم السجل التجاري | *Optional.* The Commercial Registration number issued by the competent authority. | `1010987654` |
| **`commercialRegistrationName`** | CR Name, اسم السجل التجاري | *Optional.* The official corporate name linked directly to the commercial registration document. | `شركة التوريدات العالمية المحدودة` |
| **`countryCode`** | Country, Country Code, الدولة, رمز الدولة | *Optional.* Two-letter ISO country code. Defaults to `SA` if left blank. | `SA` |
| **`phone`** | Phone, Mobile, الجوال, رقم الهاتف | *Optional.* The main telephone or mobile number for purchasing coordination. | `500000002` |
| **`email`** | Email, البريد الإلكتروني | *Optional.* Primary email address for procurement, RFQs, and automated purchase orders. | `procurement@globalsupplies.sa` |
| **`region`** | Region, المنطقة | *Optional.* Geographical region, state, or province where the vendor is located. | `المنطقة الشرقية` |
| **`city`** | City Name, المدينة | *Optional.* City name for delivery routing and logistics mapping. | `الدمام` |
| **`street`** | Street Name, الشارع | *Optional.* Street name or primary address description line. | `طريق الملك عبدالعزيز` |
| **`additionalStreet`** | Additional Street, Street2, عنوان إضافي | *Optional.* Secondary street info or nearby corporate landmarks. | `حي الفنار` |
| **`district`** | District, Neighborhood, الحي | *Optional.* The district or neighborhood name of the vendor's address. | `حي الفنار` |
| **`postalCode`** | Zip, ZIP Code, الرمز البريدي | *Optional.* Postal code or ZIP code matching the vendor's official address. | `31411` |
| **`buildingNumber`** | Building No, رقم المبنى | *Optional.* Official building number (usually 4 digits) for national address standards. | `5678` |
| **`plotIdentification`** | Office, Unit, المكتب, رقم الشقة/المكتب | *Optional.* Additional sub-premises details, such as office or warehouse unit number. | `مكتب 4` |
| **`note`** | Notes, Remarks, ملاحظات | *Optional.* Free-text area for payment terms, credit limits, or supply constraints. | `مورد رئيسي - سداد خلال 30 يوماً` |

### 4. Critical Rules & Validation Notes
1. **Mandatory Field:** Every row must include a valid Arabic Name (`nameAr`). Leaving this field blank will cause the record to fail validation.
2. **Uniqueness Constraints:** To preserve database integrity and prevent financial duplication, the system will reject a row if the **Arabic Name**, **English Name** (if provided), or **VAT Registration Number** matches an existing vendor.
3. **Format Integrity:**
   * **VAT Registration Number:** Must contain exactly 15 digits (where required by regional regulations).
   * **Country & Currency Codes:** Must strictly adhere to international standard formatting (2-letter ISO for countries, 3-letter ISO for currencies).
4. **Dynamic GL Coding:** Do not include legacy GL account codes in the template; the system establishes sequential chart of accounts mapping post-import.
5. **Subscription Constraints:** Empty lines are skipped. The maximum row volume per individual sheet upload is restricted by your current system tier subscription limits.

---

## العربية / Arabic Version

### 1. مقدمة
يوضح هذا الدليل الإرشادات والضوابط الكاملة لكيفية إعداد وتجهيز ملفات بيانات الموردين لاستيرادها بشكل جماعي وسلس باستخدام النموذج المعتمد "Vendors_template.xlsx". يضمن الالتزام بهذه الشروط سلامة ربط الموردين محاسبياً وضريبياً وتفادي أي أخطاء أثناء الرفع.

### 2. القواعد العامة للاستيراد
* **سطر العناوين (الهيدر):** يجب أن يحتوي **السطر الأول** حصراً على عناوين الأعمدة كما هي معرفة في ملف "Vendors_template.xlsx". يمنع وضع أي بيانات للموردين في هذا السطر.
* **إدخال البيانات سطر بسطر:** بدءاً من **السطر الثاني فصاعداً**، يتم إدخال بيانات مورد واحد فقط في كل صف (سطر مستقل لكل مورد).
* **دعم ثنائي اللغة لأسماء الأعمدة:** يمتلك محرك الاستيراد مرونة التعرف على العناوين باللغتين العربية والإنجليزية، طالما تطابقت المصطلحات النصية مع المسميات المعتمدة في النظام.
* **التكامل المالي التلقائي:** لا يتم الاعتماد على أرقام حسابات يدوية؛ حيث يقوم النظام تلقائياً بتوليد وتخصيص الرقم المحاسبي المتاح التالي للمورد في شجرة الحسابات (الأستاذ العام) بالتسلسل فور إتمام عملية الرفع.

### 3. مرجع وتفاصيل الأعمدة

| عنوان العمود (في النموذج) | العناوين البديلة المقبولة (عربي/إنجليزي) | الوصف التفصيلي والشروط التقنية للحقل | مثال / القيم المتاحة |
| :--- | :--- | :--- | :--- |
| **`nameAr`** | الاسم العربي, اسم المورد, Arabic Name | **حقل مطلوب.** اسم المورد الرسمي باللغة العربية تماماً كما يجب أن يظهر في أوامر الشراء، الفواتير، والتقارير المالية. | `شركة التوريدات العالمية` |
| **`nameEn`** | English Name, Name EN, الاسم الإنجليزي | *اختياري.* اسم المورد باللغة الإنجليزية للتعاملات الدولية، التقارير، والواجهات ثنائية اللغة. | `Global Supplies Co.` |
| **`currencyCode`** | رمز العملة, العملة, Currency, CurrencyId | العملة الافتراضية للتعامل مع المورد كرمز دولي ISO من 3 أحرف. في حال تركه فارغاً، يتم اعتماد العملة الأساسية للشركة تلقائياً. | `SAR` |
| **`vatRegistrationNumber`** | الرقم الضريبي, VAT Number, المورد الضريبي | *اختياري.* الرقم الضريبي للمورد المكون من 15 رقماً، وهو أساسي لإثبات ضريبة المدخلات وخصمها محاسبياً. | `310000000000003` |
| **`vatRegistrationName`** | الاسم الضريبي المسجل, VAT Registration Name | *اختياري.* الاسم الرسمي للمنشأة كما هو مسجل في شهادة ضريبة القيمة المضافة الخاصة بالمورد. | `شركة التوريدات العالمية` |
| **`commercialRegistrationNumber`** | رقم السجل التجاري, CR Number | *اختياري.* رقم السجل التجاري الرسمي للمورد الصادر من الجهات الحكومية المختصة. | `1010987654` |
| **`commercialRegistrationName`** | اسم السجل التجاري, CR Name | *اختياري.* الاسم التجاري الرسمي المرتبط برقم السجل التجاري للمورد. | `شركة التوريدات العالمية المحدودة` |
| **`countryCode`** | رمز الدولة, الدولة, Country, Country Code | *اختياري.* رمز الدولة المكون من حرفين حسب المعيار الدولي. في حال تركه فارغاً، يفترض النظام تلقائياً أنها `SA`. | `SA` |
| **`phone`** | الجوال, رقم الهاتف, Phone, Mobile | *اختياري.* رقم الهاتف أو الجوال الخاص بالمورد للتنسيق والمتابعة. | `500000002` |
| **`email`** | البريد الإلكتروني, Email | *اختياري.* البريد الإلكتروني الرئيسي لإرسال طلبات عروض الأسعار وأوامر الشراء المؤتمتة. | `procurement@globalsupplies.sa` |
| **`region`** | المنطقة, Region | *اختياري.* المنطقة الجغرافية أو الولاية التي يقع فيها مقر المورد. | `المنطقة الشرقية` |
| **`city`** | المدينة, City Name | *اختياري.* اسم المدينة لتحديد مسارات الشحن واللوجستيات. | `الدمام` |
| **`street`** | الشارع, Street Name | *اختياري.* اسم الشارع الرئيسي أو سطر العنوان الأول لمقر المورد. | `طريق الملك عبدالعزيز` |
| **`additionalStreet`** | عنوان إضافي, Additional Street, Street2 | *اختياري.* تفاصيل العنوان الإضافية أو علامات مميزة قريبة من الموقع. | `حي الفنار` |
| **`district`** | الحي, District, Neighborhood | *اختياري.* اسم الحي الذي يقع فيه مقر المورد. | `حي الفنار` |
| **`postalCode`** | الرمز البريدي, Zip, ZIP Code | *اختياري.* الرمز البريدي القياسي الخاص بالعنوان الوطني للمورد. | `31411` |
| **`buildingNumber`** | رقم المبنى, Building No | *اختياري.* رقم المبنى المكون من 4 أرقام وفقاً لمعايير العنوان الوطني. | `5678` |
| **`plotIdentification`** | المكتب, رقم المكتب, Office, Unit | *اختياري.* تفاصيل إضافية للوحدة مثل رقم المكتب أو رقم المستودع الفرعي. | `مكتب 4` |
| **`note`** | ملاحظات, Notes, Remarks | *اختياري.* مساحة نصية حرة لكتابة شروط الدفع، الحدود الائتمانية، أو أي ملاحظات توريد خاصة. | `مورد رئيسي - سداد خلال 30 يوماً` |

### 4. ملاحظات هامة وقواعد التحقق من صحة البيانات
1. **الزامية حقل الاسم العربي:** يعتبر حقل الاسم باللغة العربية (`nameAr`) متطلباً إجبارياً؛ أي سطر يخلو منه سيتم رفض استيراده تماماً.
2. **قيود ومنع التكرار (Uniqueness):** لضمان دقة الحسابات ومنع تداخل الأرصدة، يرفض النظام استيراد السطر إذا كان **الاسم العربي**، أو **الاسم الإنجليزي** (في حال إدخاله)، أو **الرقم الضريبي** مسجلاً مسبقاً لمورد آخر في النظام.
3. **التنسيقات الصارمة للحقول:**
   * **الرقم الضريبي:** يجب أن يتكون من 15 رقماً متتالياً دون أي مسافات أو رموز فرعية.
   * **رموز الدول والعملات:** يلتزم النظام بالرموز الدولية القياسية (حرفان للدولة مثل `SA` وثلاثة أحرف للعملة مثل `SAR`).
4. **شجرة الحسابات:** لا يتطلب النموذج إدخال أكواد محاسبية يدوية، فالنظام يدير تسلسل الموردين المالي آلياً فور المعالجة.
5. **استبعاد الأسطر والحدود:** يتخطى معالج الرفع الأسطر الفارغة بالكامل تلقائياً، وتخضع الحدود القصوى لعدد أسطر الملف المرفوع لباقة اشتراك المنشأة الحالية في النظام.
