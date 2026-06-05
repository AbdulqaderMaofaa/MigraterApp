# Bulk Products Import Guide | دليل استيراد المنتجات بشكل جماعي

This document serves as a complete bilingual (English/Arabic) user guide for importing products in bulk using the system template.

---

## English Version / النسخة الإنجليزية

### 1. Introduction
This guide provides explicit instructions on how to prepare and import your product catalog using the system's bulk upload Excel/CSV template. Adhering to these specifications guarantees proper schema validation, automated category alignment, and data integrity.

### 2. General Import Rules
* **Header Row:** **Row 1** must exclusively contain column headers. Do not include any product data rows here. It is highly recommended to download the system-generated template to keep headers perfectly aligned.
* **Row-by-Row Specifications:** From **Row 2 onward**, enter one product or unit variation per row. 
* **Multi-Unit & Variations Support:** For products supporting multiple units (e.g., Piece, Pack, Carton), multiple rows can share the same product `code` while specifying different unit names, sizes, prices, and barcodes.
* **Multilingual Mapping:** The import engine automatically maps and resolves headers in both English and Arabic, provided they match the system's generated template definitions.

### 3. Column Reference & Specifications

| Column Header (Template) | Field Description & Technical Rules | Example / Allowed Values |
| :--- | :--- | :--- |
| **`code`** | Unique alphanumeric identifier for the product. Must be unique per product and cannot be duplicated for entirely distinct items. | `PRD-1001` or `P00001` |
| **`nameAr`** | **Required.** Product name in Arabic. Used on Arabic invoices, receipts, and system reports. | `مياه معدنية 330مل` |
| **`nameEn`** | Product name in English. Used for multi-language user interfaces and English invoices. | `Mineral Water 330ml` |
| **`descriptionAr`** | *Optional.* Detailed product description or notes in Arabic. | `منتج تجريبي متعدد الوحدات` |
| **`descriptionEn`** | *Optional.* Detailed product description or notes in English. | `Sample multi-unit product` |
| **`productType`** | Product nature classification. Accepts explicit strings or their Arabic equivalents. Internal numeric enum codes are also accepted. | `Product`, `RawMaterial`, `Service`, `Expenses` |
| **`taxCategoryCode`** | Tax category short code from system settings. If a matching category is missing, the importer attempts to auto-create it using this and the tax rate. | `S` or `E` |
| **`taxCategoryName`** | *Optional.* Text name of the tax category, used primarily during automatic tax category creation. | `Standard Rate` |
| **`taxRate`** | The applicable tax rate percentage. Enter a standard number (e.g., `15` for 15%). | `15` |
| **`groupName`** | Product group/category name. If the group does not exist, the importer can automatically create it under your inventory settings. | `General Goods` or `مواد عامة` |
| **`branchName`** | *Optional.* The specific branch assigned to this product. Must precisely match an existing system branch name (in Arabic or English). Unknown branches will fail validation. | `Main Branch` or `الفرع الرئيسي` |
| **`initialCost`** | Initial purchase cost or reference valuation cost for the base (smallest) unit. Must be a valid decimal. | `1` or `12.50` |
| **`openingStock`** | *Optional.* Initial inventory quantity (opening stock) establishing the product header's beginning quantity. | `100` |
| **`discountRate`** | *Optional.* Default discount percentage automatically applied to this product during sales transactions. | `0` or `5` |
| **`isActiveForSales`** | Controls item visibility and eligibility in sales modules. Accepts Boolean equivalents. | `True`/`False`, `Yes`/`No`, `نعم`/`لا` |
| **`allowSalesWithoutQuantity`** | Determines if the product can be sold when the inventory level is zero or negative. | `True`/`False`, `Yes`/`No`, `نعم`/`لا` |
| **`allowSellingLessThanCost`** | Permission switch defining whether system users can sell the item below its specified cost price. | `True`/`False`, `Yes`/`No`, `نعم`/`لا` |
| **`reOrderLimit`** | The safety stock threshold. An alert or reorder report is triggered when stock drops to or below this decimal value. | `10` |
| **`unitNameAr`** | Unit name in Arabic for the current row's variation. | `حبة`, `باكت`, `كرتون` |
| **`unitNameEn`** | Unit name in English for the current row's variation. | `Piece`, `Pack`, `Carton` |
| **`unitSize`** | Multiplier factor representing the number of smallest units contained within this larger unit. (Base unit is always `1`). | `1` (for piece), `12` (for pack) |
| **`barcode`** | Unique barcode assigned to this specific unit size. Multiple barcodes for the same unit can be separated using a semicolon `;`. | `6281000000017` |
| **`withTax`** | Indicates whether the defined `salesPrice` already includes the tax percentage or if tax should be added on top. | `True`/`False`, `Yes`/`No`, `نعم`/`لا` |
| **`salesPrice`** | The retail or selling price per unit for this specific unit row. Must be a valid decimal. | `1.15` or `13.8` |
| **`purchasePrice`** | *Optional.* Purchase price per unit for this specific unit variation row, augmenting or overriding standard cost logic. | `1` or `12` |

### 4. Critical Rules & Validation Notes
1. **Uniqueness Constraints:** Both the product `code` and the `barcode` must be absolutely unique across the system. The import engine utilizes these fields as primary keys to resolve and update inventory items.
2. **Multi-Unit Configurations:** When mapping multiple units to the same product code (e.g., selling water by the *Piece* and *Carton*), make sure the base unit has a `unitSize` of `1`, and subsequent rows define the exact multiplier relative to that base unit.
3. **Data Type Formats:** All pricing, costing, stock levels, limits, and rates must be numeric decimals. No alphabetical characters or currency symbols should be included inside numeric fields.
4. **Flexible Boolean Flags:** Fields like `isActiveForSales`, `allowSalesWithoutQuantity`, `allowSellingLessThanCost`, and `withTax` accept cross-lingual inputs: English (`True`/`False`, `Yes`/`No`) and Arabic (`نعم`/`لا`).
5. **Auto-Generation Elements:** Missing product groups (`groupName`) or missing tax categories (`taxCategoryCode`) will be automatically created on-the-fly if valid parameters are provided in the respective rows.
6. **Limits & Structural Exceptions:** Completely blank lines are ignored. Total rows per file may be governed by your organization's subscription tier limits.

---

## العربية / Arabic Version

### 1. مقدمة
يوضح هذا الدليل الإرشادات التفصيلية لكيفية تجهيز وإعداد ملف استيراد المنتجات بشكل جماعي باستخدام نموذج النظام (Excel أو CSV). يضمن الالتزام بهذه الشروط والضوابط نجاح مطابقة البيانات، والتعرف التلقائي على المجموعات والضرائب، وسلامة قيود المخزون.

### 2. القواعد العامة للاستيراد
* **سطر العناوين (الهيدر):** يجب أن يحتوي **السطر الأول** حصراً على عناوين الأعمدة. يمنع وضع أي بيانات منتجات في السطر الأول. يوصى دائماً بتحميل النموذج مباشرة من النظام لضمان توافق أسماء الأعمدة.
* **إدخال البيانات سطر بسطر:** بدءاً من **السطر الثاني فصاعداً**، يتم إدخال بيانات منتج واحد أو وحدة قياس معينة في كل صف.
* **دعم تعدد الوحدات والمتغيرات:** بالنسبة للمنتجات التي تدعم أكثر من وحدة قياس (مثل: حبة، باكت، كرتون)، يمكن تكرار نفس كود المنتج (`code`) في عدة أسطر مع تغيير اسم الوحدة وحجمها وسعرها وباركودها في كل سطر.
* **دعم ثنائي اللغة:** يتعرف محرك الاستيراد في النظام تلقائياً على العناوين سواء كانت مكتوبة باللغة العربية أو الإنجليزية، بشرط مطابقتها للمصطلحات المعتمدة في النموذج.

### 3. مرجع وتفاصيل الأعمدة

| عنوان العمود (في النموذج) | الوصف الشامل للحقل والقواعد التقنية | مثال / القيم المتاحة |
| :--- | :--- | :--- |
| **`code`** | كود المنتج (المعرف الفريد). يجب أن يكون فريداً لكل منتج ولا يتكرر لعناصر مختلفة تماماً. | `PRD-1001` أو `P00001` |
| **`nameAr`** | **حقل مطلوب.** اسم المنتج باللغة العربية. يظهر في الفواتير، الإيصالات، والتقارير. | `مياه معدنية 330مل` |
| **`nameEn`** | اسم المنتج باللغة الإنجليزية. يستخدم في واجهات المستخدم ثنائية اللغة وفواتير الإنجليزية. | `Mineral Water 330ml` |
| **`descriptionAr`** | *اختياري.* وصف تفصيلي للمنتج أو ملاحظات باللغة العربية. | `منتج تجريبي متعدد الوحدات` |
| **`descriptionEn`** | *اختياري.* وصف تفصيلي للمنتج أو ملاحظات باللغة الإنجليزية. | `Sample multi-unit product` |
| **`productType`** | طبيعة أو نوع المنتج. يقبل القيم النصية الصريحة بالإنجليزية أو ما يعادلها بالعربية، أو الرموز الرقمية (Enum). | `Product`, `RawMaterial`, `Service`, `Expenses` |
| **`taxCategoryCode`** | رمز فئة الضريبة المعرف في إعدادات النظام. إذا كانت الفئة غير موجودة، يحاول النظام إنشائها تلقائياً بناءً على هذا الرمز ونسبة الضريبة. | `S` أو `E` |
| **`taxCategoryName`** | *اختياري.* الاسم النصي لفئة الضريبة، ويستخدم عند إنشاء الفئة ضريبية تلقائياً. | `Standard Rate` |
| **`taxRate`** | نسبة الضريبة المطبقة كقيمة مئوية. أدخل الرقم مباشرة (مثل `15` لتعني 15%). | `15` |
| **`groupName`** | اسم مجموعة/تصنيف المنتج. إذا كانت المجموعة غير موجودة، يقوم النظام بإنشائها تلقائياً ضمن إعدادات المخزون. | `مواد عامة` أو `General Goods` |
| **`branchName`** | *اختياري.* اسم الفرع المرتبط بالمنتج. يجب أن يطابق تماماً اسماً لفرع قائم في النظام (بالعربية أو الإنجليزية). الأسماء المجهولة تؤدي لرفض السطر. | `الفرع الرئيسي` أو `Main Branch` |
| **`initialCost`** | التكلفة الأولية للشراء أو تكلفة التقييم المرجعية للوحدة الأساسية (الأصغر). يجب أن تكون رقماً عشرياً صحيحاً. | `1` أو `12.50` |
| **`openingStock`** | *اختياري.* كمية المخزون الافتتاحية (أول المدة) التي تبدأ بها حركة هذا المنتج على مستوى رأس بطاقة المنتج. | `100` |
| **`discountRate`** | *اختياري.* نسبة الخصم الافتراضية التي تُطبق تلقائياً على هذا المنتج عند إدراجه في فواتير المبيعات. | `0` أو `5` |
| **`isActiveForSales`** | تحديد ما إذا كان المنتج نشطاً ومتاحاً للبيع في فواتير ونقاط البيع. يقبل القيم المنطقية بشتى صيغها. | `True`/`False`, `Yes`/`No`, `نعم`/`لا` |
| **`allowSalesWithoutQuantity`** | السماح بالبيع بالسالب (البيع بدون توفر كمية في المخزن). | `True`/`False`, `Yes`/`No`, `نعم`/`لا` |
| **`allowSellingLessThanCost`** | السماح للمستخدمين ببيع هذا المنتج بسعر أقل من تكلفته المحددة. | `True`/`False`, `Yes`/`No`, `نعم`/`لا` |
| **`reOrderLimit`** | حد إعادة الطلب (مستوى الأمان للمخزون). يصدر النظام تنبيهاً عندما تصل كمية المنتج لهذا الحد أو أقل. | `10` |
| **`unitNameAr`** | اسم وحدة القياس باللغة العربية للسطر الحالي. | `حبة`, `باكت`, `كرتون` |
| **`unitNameEn`** | اسم وحدة القياس باللغة الإنجليزية للسطر الحالي. | `Piece`, `Pack`, `Carton` |
| **`unitSize`** | حجم الوحدة: معامل يمثل عدد الوحدات الأصغر المحتواة داخل هذه الوحدة الكبيرة. (الوحدة الصغرى حجمها دائماً `1`). | `1` (للحبة)، `12` (للباكت) |
| **`barcode`** | الباركود الخاص بوحدة القياس المحددة في هذا السطر. يمكن إدخال عدة باركودات لنفس الوحدة بالفصل بينها بفاصلة منقوطة `;`. | `6281000000017` |
| **`withTax`** | يحدد ما إذا كان سعر البيع (`salesPrice`) شاملاً لضريبة القيمة المضافة أم أن الضريبة تُضاف فوق السعر. | `True`/`False`, `Yes`/`No`, `نعم`/`لا` |
| **`salesPrice`** | سعر البيع للوحدة المحددة في هذا السطر. يجب أن يكون رقماً عشرياً صحيحاً. | `1.15` أو `13.8` |
| **`purchasePrice`** | *اختياري.* سعر الشراء الخاص بوحدة القياس في هذا السطر، ويستخدم لتكملة أو تجاوز منطق حساب التكلفة الافتراضي. | `1` أو `12` |

### 4. ملاحظات هامة وقواعد التحقق من صحة البيانات
1. **شروط الفرادة (Uniqueness):** يجب أن يكون كود المنتج (`code`) والباركود (`barcode`) فريدين تماماً على مستوى النظام؛ حيث يعتمد عليهما محرك الاستيراد كمفاتيح أساسية للتعرف على المنتجات وتحديث بياناتها.
2. **إعدادات تعدد الوحدات (Multi-Unit):** عند ربط عدة وحدات لنفس المنتج (مثل بيع المياه بالحبة والكرتون)، تأكد من أن السطر الأول للوحدة الصغرى يحمل حجم وحدة (`unitSize`) يساوي `1`، والأسطر التالية تحدد الحجم الفعلي كمضاعف للوحدة الصغرى.
3. **صيغ البيانات الرقمية:** يجب أن تحتوي جميع حقول الأسعار، التكاليف، الكميات الافتتاحية، والحدود على أرقام عشرية فقط، ويمنع إدخال أي رموز عملات أو نصوص بداخلها.
4. **مرونة الحقول المنطقية:** الحقول التي تقبل نعم/لا (مثل نشط للبيع، شامل الضريبة، البيع بدون كمية) تدعم المدخلات الإنجليزية والعملية مثل (`True`/`False` أو `Yes`/`No`) والمدخلات العربية (`نعم`/`لا`).
5. **الإنشاء الآلي للعناصر:** المجموعات وعناصر الضريبة غير المعرفة مسبقاً في النظام سيتم إنشاؤها وتكوينها تلقائياً أثناء الرفع طالما تم توفير قيم صحيحة لها في أسطر الملف.
6. **الصفوف الفارغة والحدود:** يتم تخطي الصفوف الفارغة بالكامل بشكل آلي. قد يتم تقييد الحد الأقصى لعدد الأسطر المرفوعة بناءً على نوع باقة الاشتراك الخاصة بالمنشأة.
