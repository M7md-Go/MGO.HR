# DATABASE_COMPATIBILITY.md — توافق Access ↔ PostgreSQL

> موثّق ضمن المرحلة الأولى (Database Layer Refactoring). كل قاعدة هنا مأخوذة من الكود الفعلي:
> `HR.DAL/Providers/PostgreSqlSqlTranslator.cs`، `HR.DAL/Providers/AccessDialect.cs`، `HR.DAL/Providers/PostgreSqlDialect.cs`، `HR.DAL/Db.cs`.

---

## 1. القاعدة الحاكمة: اكتب بلهجة Access

- كل كود DAL يُكتب **بلهجة Access (Jet SQL)** — أسماء بأقواس مربعة `[Table]`، `Now()`، `True/False`، `TOP n`، `@@IDENTITY`.
- عند العمل على PostgreSQL، تمر النصوص عبر **`PostgreSqlSqlTranslator.ToPostgreSql`** داخل `Db.SetCommandText/CreateCommand` — نقطة الترجمة **المركزية الوحيدة**.
- ممنوع كتابة SQL خاص بـ PostgreSQL داخل BLL/UI أو داخل Calculators.

## 2. قواعد الترجمة المطبَّقة فعليًا (متحقَّق من المصدر)

| لهجة Access (المصدر في الكود) | PostgreSQL (بعد الترجمة) |
|---|---|
| `[TableName]` / `[Column]` | معرفات بحروف صغيرة بلا أقواس |
| `@@IDENTITY` | `LASTVAL()` |
| `Now()` | `now()` |
| `True` / `False` | `TRUE` / `FALSE` |
| `TOP n ...` | `... LIMIT n` |

## 3. أماكن الاختلاف التي يجب الانتباه لها عند كتابة كود جديد

| المحور | Access | PostgreSQL |
|---|---|---|
| المعاملات | `OleDbTransaction` | `NpgsqlTransaction` |
| إنشاء الملف/القاعدة | ADOX COM (Jet 4.0) | أوامر SQL إدارية عبر `OpenAdminConnection` |
| الترقيات البنيوية | `DbInitializer.Upgrades` (EnsureColumn الإجرائي) | `PostgreSqlSchemaUpgrades` (نصوص ترقية موقّعة بعقد التقارب 0/29/0 — DB41–DB43) |
| أنواع البيانات | DATETIME / LONGCHAR / YESNO | timestamptz / text / boolean |
| فراغ النص | سلسلة فارغة '' شائعة | يُفضَّل NULL؛ الترجمة لا تحوّل الفلسفة |
| الهوية | AutoNumber + @@IDENTITY | SERIAL/IDENTITY + LASTVAL() |

## 4. عقد التقارب (Convergence Contract)

- خطة الترقية الكاملة يجب أن تصل إلى **صفر عبارات متبقية** بعد تشغيلها كاملًا — مثبَّت باختبارات **DB41–DB43**.
- أي إضافة ترقية جديدة يجب أن تحافظ على هذا العقد (تشغيل الخطة مرتين = صفر تغيير).

## 5. المعاملات — النمط المرجعي

- العمليات البسيطة: `Db.ExecuteInTransaction<T>` (أو `ExecuteInTransaction(string[])` في المزوّدين) — مع تسجيل فشل التراجع الآن عبر `Logger.LogError` (DB1c).
- المواقع اليدوية الثلاثة **موثَّقة كنمط مرجعي للكود الجديد ولا يُعاد كتابتها** (قرار معتمد ضمن أصغر نطاق):
  1. `AttendanceDAL.WriteEngineResults` — توزيع نتائج المحرك على عدة جداول.
  2. `FingerprintDAL.InsertLogsCore` — دلالة إعادة محاولة خاصة للدفعات.
  3. `ScheduleDAL.ReplaceEmployeeDetails` — استبدال كامل بتفريغ ثم إدخال.

## 6. الصدق في الاختبار — قراءة إلزامية

> ⚠️ **لم تُنفَّذ اختبارات تكامل فعلية على Access أو PostgreSQL في بيئة تطوير هذه المرحلة** (لا توجد قاعدة بيانات متاحة هنا).
> ما نُفِّذ فعليًا: فحوصات بنية المصدر (توازن الأقواس، مسح C#5، فحص توقيعات الأعضاء، التماسك البايتي للتقسيم) واختبارات HR.Tests الوحدوية (135) عبر CI.
> أي ادعاء بتوافق SQL بين المحركين يبقى **غير مثبت حتى تُشغَّل قاعدة البيانات المقابلة** — وفق بند المرحلة الثامنة (اختبارات تكامل حقيقية).
