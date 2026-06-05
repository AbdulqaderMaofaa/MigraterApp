# Bulk Opening Inventory Import Guide | دليل استيراد المخزون الافتتاحي بشكل جماعي

This document serves as a complete bilingual (English/Arabic) user guide for importing opening inventory (stock) balances in bulk using the system template.

---

## English Version / النسخة الإنجليزية

### 1. Introduction
This guide provides clear specifications on how to prepare and bulk import opening stock quantities and valuations into your designated warehouses. Using this Excel/CSV template ensures that inventory ledger valuations align seamlessly with physical store audits.

### 2. General Import Rules
* **Header Row:** **Row 1** must contain the column headers exactly as specified. Do not place any raw product quantities or warehouse data in the first row.
* **Row-by-Row Entry:** From **Row 2 onward**, enter exactly one item unit variation and warehouse allocation per row.
* **Multilingual Header Support:** The system automatically identifies headers in both Arabic and English, provided the text matches the predefined system-generated template terms.
* **Data Clearness:** While entering the product code alone might work for basic configurations, providing **both the Product Code and the Barcode** is the recommended method to guarantee the system precisely updates the correct unit of measure.

### 3. Column Reference & Specifications

| Column Header (Template) | Alternative Headers (EN/AR) | Description & Technical Specifications | Example / Allowed Values |
| :--- | :--- | :--- | :--- |
| **`productCode`** | Product Code, Code, كود المنتج, رقم الصنف | **Required.** The unique product identifier exactly as registered in the product master list. | `PRD-1001` |
| **`barcode`** | Barcode, الباركود, رمز شريطي | The specific barcode belonging to the product unit of measure for which you are establishing opening stock. | `6281000000017` |
| **`unitSize`** | Unit Size, Size, حجم الوحدة | The unit conversion factor or size as a decimal (e.g., `1` for a base unit piece, `12` for a carton containing 12 pieces). Defaults to `1` if left blank. | `1` or `12` |
| **`quantity`** | Quantity, Qty, الكمية, الكمية الافتتاحية | The physical opening stock quantity available in the specified warehouse. Supports decimals; both comma `,` and dot `.` act as valid separators. | `50` or `10.5` |
| **`costAmount`** | Cost, Cost Amount, التكلفة, سعر الشراء, Initial Cost | The valuation cost per unit item for inventory costing. This value establishes the starting asset value of the inventory. Supports decimals. | `12.50` |
| **`storeName`** | Store Name, Warehouse, اسم المستودع, المستودع, اسم المخزن | **Required.** The exact name of the warehouse or storage location where the stock is held. Must match your system's organizational chart exactly. | `Main Warehouse` or `المستودع الرئيسي` |

### 4. Critical Rules & Validation Notes
1. **Warehouse Resolution:** The value provided in `storeName` must completely match an existing, active warehouse registered in the system. Any unregistered or misspelled warehouse name will cause the entire row to fail.
2. **Product & Unit Matching:** Each row must accurately resolve to an existing product using the `productCode` and must match the defined unit definition using the `barcode` and `unitSize`. 
3. **Numeric Constraints:** Both `quantity` and `costAmount` fields must contain only valid decimal numbers. Never include alphabet characters, fractions, or currency letters inside these cells.
4. **Empty Row Handling:** Completely empty lines are naturally ignored by the import wizard.
5. **Subscription Tier Limits:** The maximum line item count per import sheet may be constrained by your enterprise tenant subscription plan. An error or warning alert will block the process if limits are breached.

---

## العربية / Arabic Version

### 1. مقدمة
يوضح هذا الدليل الإرشادات التفصيلية لكيفية إعداد وتجهيز ملفات استيراد المخزون الافتتاحي (بضاعة أول المدة) بشكل جماعي وبطريقة صحيحة باستخدام نموذج النظام (Excel أو CSV). يضمن الالتزام بهذه القواعد مطابقة كميات وقيم المخزون بدقة مع مستودعاتك الحالية.

### 2. القواعد العامة للاستيراد
* **سطر العناوين (الهيدر):** يجب أن يحتوي **السطر الأول** حصراً على عناوين الأعمدة. يمنع وضع أي كميات أو بيانات مخزون في هذا السطر. يُفضل دائماً تحميل النموذج الجاهز من النظام لضمان التوافق التام.
* **إدخال البيانات سطر بسطر:** بدءاً من **السطر الثاني فصاعداً**، يتم إدخال سطر مستقل لكل صنف ووحدة مستودعية؛ حيث يمثل كل صف كمية وتكلفة صنف معين داخل مستودع محدد.
* **دعم ثنائي اللغة للـ عناو ين:** يمتلك محرك الاستيراد مرونة التعرف على العناوين باللغتين العربية والإنجليزية، طالما تطابقت المصطلحات النصية مع المسميات المعتمدة في النظام.
* **دقة تحديد الوحدات:** بالرغم من إمكانية التعرف على الصنف عبر الكود فقط في الحالات البسيطة، إلا أن إدخال **كود المنتج والباركود معاً** هو الطريقة المثلى والأكثر دقة لضمان اختيار وحدة القياس الصحيحة (حبة، كرتون، إلخ) أثناء التحديث.

### 3. مرجع وتفاصيل الأعمدة

| عنوان العمود (في النموذج) | العناوين البديلة المقبولة (عربي/إنجليزي) | الوصف التفصيلي والشروط التقنية للحقل | مثال / القيم المتاحة |
| :--- | :--- | :--- | :--- |
| **`productCode`** | كود المنتج, رقم الصنف, Product Code, Code | **حقل مطلوب.** كود المعرف الخاص بالمنتج تماماً كما هو مسجل في قائمة المنتجات الأساسية بالنظام. | `PRD-1001` |
| **`barcode`** | الباركود, رمز شريطي, Barcode | الباركود الخاص بوحدة القياس المعينة للمنتج والتي تقوم بفتح رصيد مخزني لها حالياً. | `6281000000017` |
| **`unitSize`** | حجم الوحدة, Size, Unit Size | معامل تحويل الوحدة أو حجمها كعدد عشري (مثال: `1` للوحدة الأساسية كالحبة، أو `12` للكرتون الذي يحتوي على 12 حبة). القيمة الافتراضية هي `1` إذا ترك فارغاً. | `1` أو `12` |
| **`quantity`** | الكمية, الكمية الافتتاحية, Quantity, Qty | الكمية المخزنية الفعلية المتوفرة في المستودع المحدد. يقبل النظام الأعداد العشرية، ويمكن استخدام النقطة `.` أو الفاصلة `,` كفاصل عشري. | `50` أو `10.5` |
| **`costAmount`** | التكلفة, سعر الشراء, Initial Cost, Cost | تكلفة الوحدة الواحدة لأغراض التقييم المخزني. تعتمد هذه القيمة لتأسيس قيمة أصول المخزون أول المدة. يدعم الكسور العشرية. | `12.50` |
| **`storeName`** | اسم المستودع, المستودع, اسم المخزن, Store Name | **حقل مطلوب.** الاسم الدقيق للمستودع أو الموقع التخزيني الذي تقع فيه البضاعة. يجب أن يطابق تماماً اسم المستودع كما هو معرف بهيكل المنشأة في النظام. | `المستودع الرئيسي` أو `Main Warehouse` |

### 4. ملاحظات هامة وقواعد التحقق من صحة البيانات
1. **صحة واسم المستودع:** يجب أن تطابق القيمة المكتوبة في حقل `storeName` اسماً لمستودع قائم ونشط في النظام بالفعل. أي خطأ إملائي أو مستودع غير معرف سيؤدي إلى فشل استيراد السطر بالكامل.
2. **مطابقة الصنف والوحدة:** يجب أن يرتبط كل سطر بمنتج صحيح في النظام عبر `productCode` وأن تتوافق وحدة القياس المحددة عبر حقل `barcode` و `unitSize` مع التعريفات المسجلة مسبقاً لبطاقة هذا المنتج.
3. **الصيغ الرقمية الصارمة:** حقول الكمية (`quantity`) والتكلفة (`costAmount`) يجب أن تقتصر على أرقام محاسبية عشرية فقط. يُمنع وضع أي نصوص أو رموز عملات داخل هذه الخلايا.
4. **تخطي الأسطر الفارغة:** يتم استبعاد وتخطي الأسطر الفارغة تماماً من الملف بشكل تلقائي أثناء المعالجة.
5. **حدود باقات الاشتراك:** قد يكون الحد الأقصى لعدد الصفوف المسموح برفعها في ملف الاستيراد الواحد مقيداً بنوع باقة الاشتراك الخاصة بالمنظمة، وسيظهر تنبيه أو رسالة خطأ في حال تجاوز هذا الحد.
