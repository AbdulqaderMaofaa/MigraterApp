# دليل استيراد دليل الحسابات (Chart of Accounts Import Guide)

## مقدمة | Introduction
هذا المستند يوضح طريقة استيراد دليل الحسابات (GL Chart of Accounts) عبر ملف Excel، مع شرح الأعمدة والقواعد المطلوبة لضمان نجاح عملية الاستيراد.

This document explains how to import the General Ledger Chart of Accounts using an Excel file, including column definitions and validation rules to ensure successful import.

---

# كيفية الاستيراد | How to Import

- يجب أن يحتوي الصف الأول على العناوين فقط.
  The first row must contain headers only.

- تبدأ البيانات من الصف الثاني.
  Data must start from row 2.

- لا تقم بتكرار رقم الحساب داخل نفس الملف.
  Do not duplicate `accountNumber` within the same file.

- يتم معالجة الحسابات حسب المستوى ثم رقم الحساب.
  Rows are processed by level first, then by account number.

- في حال وجود `accountNumber` مسبقاً يتم تحديث الحساب.
  If `accountNumber` already exists, the system will update the account.

- يجب استخدام نفس العناوين الموجودة في القالب.
  Use exact template headers to avoid mapping issues.

---

# قواعد مهمة | Important Rules

- يجب أن يكون `level` بين 1 و 6.
  `level` must be between 1 and 6.

- عند `level = 1` يجب أن يكون `parentAccountNumber` فارغاً.
  When `level = 1`, `parentAccountNumber` must be empty.

- عند `level > 1` يجب تحديد `parentAccountNumber`.
  When `level > 1`, `parentAccountNumber` is required.

- للحسابات من المستوى 4 إلى 6 يجب أن يكون هناك تسلسل أبوي صحيح.
  Levels 4–6 require a valid parent hierarchy chain.

- القيم المسموحة لـ `accountNature`:
  Allowed values: `DEBIT`, `CREDIT`, `DEBIT_CREDIT`

- الحقول التالية إلزامية في كل صف:
  The following fields are required in every row:
  `group`, `classification`, `level`, `accountNumber`, `nameAr`

- الحقل `isParent` يقبل:
  `True / False / 1 / 0 / Yes / No`

---

# شرح الأعمدة | Column Reference

## parentAccountNumber
- عربي: رقم الحساب الأب
- English: Parent account number
- ملاحظات: مطلوب إذا كان المستوى أكبر من 1

---

## accountNumber
- عربي: رقم الحساب
- English: Unique account number
- ملاحظات: يجب أن يكون فريداً

---

## nameAr
- عربي: اسم الحساب بالعربية
- English: Account name in Arabic
- ملاحظات: إلزامي

---

## nameEn
- عربي: اسم الحساب بالإنجليزية
- English: Account name in English
- ملاحظات: اختياري لكن يُفضل إدخاله

---

## accountNature
- عربي: طبيعة الحساب
- English: Account nature
- القيم: `DEBIT`, `CREDIT`, `DEBIT_CREDIT`

---

## level
- عربي: مستوى الحساب
- English: Hierarchy level
- ملاحظات: من 1 إلى 6

---

## intermediateAccount
- عربي: حساب وسيط
- English: Intermediate account
- ملاحظات: اختياري

---

## categoryType
- عربي: نوع التصنيف
- English: Category type
- ملاحظات: اختياري حسب النظام

---

## group
- عربي: مجموعة الحساب
- English: Financial statement group
- ملاحظات: إلزامي

---

## classification
- عربي: التصنيف المحاسبي
- English: Account classification
- ملاحظات: إلزامي

---

## isParent
- عربي: هل الحساب أب؟
- English: Is parent account
- القيم: True / False / 1 / 0 / Yes / No

---

# ملاحظات إضافية | Additional Notes

- أي خطأ في أي صف يؤدي إلى رفضه.
  Any row-level validation error will cause rejection of that row.

- يتم التحقق من القيم حسب القوائم المسموحة فقط.
  Only allowed enum values are accepted.

- تحديث الحسابات يتم بناءً على `accountNumber`.
  Updates are performed based on `accountNumber`.

---

# نهاية الدليل | End of Guide