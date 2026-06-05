# Bulk Opening Balance Import Guide | دليل استيراد الأرصدة الافتتاحية بشكل جماعي

This document serves as a complete bilingual (English/Arabic) user guide for importing opening balances in bulk using the system template.

---

## English Version / النسخة الإنجليزية

### 1. Introduction
This guide explains how to properly prepare and bulk import opening balance journal entries using the system's Excel or CSV template. Following these guidelines ensures smooth data validation and avoids import failures.

### 2. General Import Rules
* **Header Row:** **Row 1** must contain the column headers exactly as specified. Do not place any journal or transaction data in the first row.
* **Row-by-Row Entry:** From **Row 2 onward**, enter exactly one ledger line per row. Each row represents either a debit or a credit entry for a specific account.
* **Multilingual Support:** The system automatically maps and recognizes headers in both English and Arabic, as long as the wording aligns with the generated template definitions.
* **Journal Grouping (Batching):** Rows sharing the same Reference Number (`refNumber`) are grouped together and imported as a **single multi-line opening balance journal entry**. If the reference cell is left blank, the system automatically uses the reference from the row immediately above it.

### 3. Column Reference & Specifications

| Column Header (Template) | Alternative Headers (EN/AR) | Description | Example / Allowed Values |
| :--- | :--- | :--- | :--- |
| **`accountNumber`** | Account Number, رقم الحساب | The General Ledger (GL) account number exactly as configured in your Chart of Accounts. *Required unless `AccountId` is provided.* | `110101` |
| **`debitAmount`** | Debit, المبلغ المدين, مدين | The debit amount for this ledger line. Enter `0` if the line is credit-only. Decimals are supported; both comma `,` and dot `.` serve as decimal separators. | `1000` |
| **`creditAmount`** | Credit, المبلغ الدائن, دائن | The credit amount for this ledger line. Enter `0` if the line is debit-only. Decimals are supported; both comma `,` and dot `.` serve as decimal separators. | `0` or `1000` |
| **`currencyCode`** | Currency, رمز العملة, CurrencyId | Currency identifier: supports ISO codes, standard currency symbols matching the system, or internal system numeric currency IDs. | `SAR` |
| **`exchangeRate`** | ExchangeRate, سعر الصرف | Exchange rate relative to your local base currency. Defaults to `1` if omitted, blank, or invalid. | `1` |
| **`comment`** | Comment, ملاحظة, بيان | An optional line-level note, remark, or detailed explanation for this specific line item. | `رصيد مدين` |
| **`journalDate`** | Journal Date, تاريخ القيد | *Optional.* The entry date for the entire journal group. The system extracts this from the **first row** of the group. Format: `YYYY-MM-DD`. If blank, it defaults to the active financial year's start date. | `2026-01-01` |
| **`description`** | Description, البيان العام | *Optional.* General header description for the opening-balance journal entry. The system extracts this from the **first row** of the group. | `رصيد افتتاحي بداية السنة` |
| **`refNumber`** | Ref Number, المرجع | Reference or batch key used to group rows into one journal. Rows with identical values belong to the same entry. | `OB-2026-OPEN` |

### 4. Critical Rules & Validation Notes
1. **Account Integrity:** Every imported line must resolve to an existing GL account in the system using either `accountNumber` or the internal `AccountId`.
2. **Single Amount Restriction:** On any individual row, you can enter either a debit amount OR a credit amount greater than zero—**never both** on the same row.
3. **Journal Balancing Rule:** For each unique journal entry (grouped by `refNumber`), the entry **must be balanced**. This means:
   $$\Sigma (	ext{Debit Amount} 	imes 	ext{Exchange Rate}) = \Sigma (	ext{Credit Amount} 	imes 	ext{Exchange Rate})$$
   Unbalanced groups will fail validation and reject import.
4. **Data Fallbacks:** Missing dates default to the current active financial year's starting date. Missing or invalid exchange rates default to `1`.
5. **System Boundaries:** Completely empty rows are skipped automatically. The maximum number of records per import may be limited based on your active organization subscription plan.

---

## العربية / Arabic Version

### 1. مقدمة
يوضح هذا الدليل كيفية إعداد وتجهيز ملفات الأرصدة الافتتاحية لاستيرادها بشكل جماعي وسلس باستخدام نموذج النظام (Excel أو CSV). يرجى اتباع التعليمات المذكورة أدناه لضمان نجاح عملية التحقق وتجنب أي أخطاء أثناء الرفع.

### 2. القواعد العامة للاستيراد
* **سطر العناوين (الهيدر):** يجب أن يحتوي **السطر الأول** على عناوين الأعمدة فقط. يمنع وضع أي بيانات محاسبية أو قيود في السطر الأول.
* **إدخال البيانات سطر بسطر:** بدءاً من **السطر الثاني فصاعداً**، يتم إدخال سطر محاسبي واحد فقط في كل صف. يمثل كل صف إما حركة مدينة أو حركة دائنة لحساب معين.
* **دعم ثنائي اللغة:** يتعرف النظام تلقائياً على العناوين سواء كانت مكتوبة باللغة العربية أو الإنجليزية، بشرط مطابقتها للمصطلحات المعتمدة في النموذج.
* **تجميع أسطر القيد (الدفعة):** الأسطر المحاسبية التي تشترك في نفس "رقم المرجع" (`refNumber`) يتم تجميعها معاً واستيرادها كـ **قيد أرصدة افتتاحية واحد متعدد الأسطر**. في حال ترك حقل المرجع فارغاً، يقوم النظام تلقائياً بتكرار المرجع المذكور في السطر الذي يسبقه مباشرة.

### 3. مرجع وتفاصيل الأعمدة

| عنوان العمود (في النموذج) | العناوين البديلة المقبولة (عربي/إنجليزي) | الوصف الشامل للحقل | مثال / القيم المتاحة |
| :--- | :--- | :--- | :--- |
| **`accountNumber`** | رقم الحساب, Account Number | رقم حساب الأستاذ العام تماماً كما هو معرف في دليل الحسابات (شجرة الحسابات). *مطلوب إلا في حال استخدام معرف الحساب الداخلي `AccountId`.* | `110101` |
| **`debitAmount`** | المبلغ المدين, مدين, Debit | القيمة المدينة للسطر الحالي. أدخل القيمة `0` إذا كان السطر دائناً فقط. يقبل النظام الكسور العشرية، ويمكن استخدام النقطة `.` أو الفاصلة `,` كفاصل عشري. | `1000` |
| **`creditAmount`** | المبلغ الدائن, دائن, Credit | القيمة الدائنة للسطر الحالي. أدخل القيمة `0` إذا كان السطر مديناً فقط. يقبل النظام الكسور العشرية، ويمكن استخدام النقطة `.` أو الفاصلة `,` كفاصل عشري. | `0` أو `1000` |
| **`currencyCode`** | رمز العملة, Currency, CurrencyId | محدد العملة: يدعم رموز العملات الدولية ISO، أو الرموز النصية المطابقة للنظام، أو المعرف الرقمي الداخلي للعملة. | `SAR` |
| **`exchangeRate`** | سعر الصرف, ExchangeRate | سعر صرف العملة مقابل العملة المحلية الأساسية للنظام. القيمة الافتراضية هي `1` في حال إهمالها أو إدخال قيمة غير صحيحة. | `1` |
| **`comment`** | ملاحظة, بيان, Comment | حقل اختياري لكتابة أي ملاحظة أو شرح تفصيلي مخصص للسطر المحاسبي الحالي فقط. | `رصيد مدين` |
| **`journalDate`** | تاريخ القيد, Journal Date | *اختياري.* تاريخ القيد المحاسبي للمجموعة كاملة. يقوم النظام بأخذ التاريخ من **السطر الأول** في المجموعة المحاصرة بنفس المرجع. الصيغة: `YYYY-MM-DD`. إذا ترك فارغاً، يتم استخدام تاريخ بداية السنة المالية النشطة. | `2026-01-01` |
| **`description`** | البيان العام, Description | *اختياري.* الوصف العام لقيد الأرصدة الافتتاحية بأكمله. يتم استخراجه من **السطر الأول** للمجموعة. | `رصيد افتتاحي بداية السنة` |
| **`refNumber`** | المرجع, Ref Number | مفتاح المرجع أو الدفعة المستخدم لتجميع الأسطر في قيد واحد. الأسطر التي تحمل نفس القيمة تنتمي لنفس القيد المحاسبي. | `OB-2026-OPEN` |

### 4. ملاحظات هامة وقواعد التحقق من صحة البيانات
1. **صحة الحسابات:** يجب أن يرتبط كل سطر بحساب أستاذ عام صحيح وموجود مسبقاً في النظام، إما عبر رقم الحساب (`accountNumber`) أو معرّف الحساب الداخلي (`AccountId`).
2. **شرط المبلغ الأحادي:** يجب في السطر الواحد إدخال قيمة إما في خانة المدين أو خانة الدائن أكبر من الصفر — **ولا يمكن أبداً إدخال مبالغ في الخانتين معاً لنفس السطر**.
3. **قاعدة توازن القيد الافتتاحي:** لكل قيد افتتاحى مستقل (مجمع بواسطة `refNumber`)، يجب أن يكون القيد متوازناً تماماً، بحيث:
   $$\Sigma (	ext{المبلغ المدين} 	imes 	ext{سعر الصرف}) = \Sigma (	ext{المبلغ الدائن} 	imes 	ext{سعر الصرف})$$
   أي مجموعة قيود غير متوازنة سيتم رفض استيرادها بالكامل.
4. **القيم الافتراضية التلقائية:** عند غياب تاريخ القيد، يعتمد النظام تاريخ بداية السنة المالية النشطة تلقائياً. وعند غياب سعر الصرف أو عدم صحته، يتم اعتباره `1`.
5. **حدود النظام واستبعاد البيانات:** يتم تخطي الصفوف الفارغة بالكامل بشكل آلي. قد يتم تقييد الحد الأقصى لعدد الأسطر المرفوعة في المرة الواحدة بناءً على نوع باقة الاشتراك الخاصة بالمنشأة.
