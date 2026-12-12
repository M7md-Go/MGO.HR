# CHANGELOG_REFACTORING.md — سجل تغييرات إعادة الهيكلة التدريجية

> سجل مخصص لتغييرات خطة `REFACTORING_ROADMAP.md` (منفصل عن `CHANGELOG.md` الوظيفي).
> القاعدة: كل بند يذكر ما تغيّر فعليًا، وما لم يُختبر صراحةً، وطريقة التراجع.

---

## المرحلة صفر — Architecture Baseline (قراءة فقط، صفر تعديل برمجي)

- **الالتزام:** `48abfd5` — توثيق فقط.
- **المخرجات:** `Docs/ARCHITECTURE_BASELINE.md` (15 قسمًا: خريطة 8 مشاريع/314 ملفًا/≈61,035 سطرًا، رسم الاعتماديات، الربطات الخاطئة N1–N6 بمواقعها بالسطر، أعلى 20 كلاسًا بالحجم، التكرار، تدفق اختيار قاعدة البيانات، جدول فروق Access/PG، فحص أمني أولي، جرد الاختبارات 135، مخاطر R1–R8، 12 أولوية) و`Docs/REFACTORING_ROADMAP.md` (المراحل 1–8 بأهدافها وبوابات الخروج والتراجع، ومصفوفة الوثائق، والقرارات الأربعة التي اعتمدها المستخدم).
- **اختبار:** لا ينطبق (لا كود). **التراجع:** حذف الوثيقتين.

---

## المرحلة الأولى — Database Layer Refactoring (HR.DAL)

### DB1a — تنظيم مجلدات HR.DAL (`ff62c7b`)

- **تغيير:** نقل نظيف (`git mv`) لـ 19 ملفًا إلى `Abstractions/` (العقود)، `Providers/` (المزوّدات واللهجات والمترجم والتكوين والمصنِّف)، `Schema/` (المهيّئ والترقيات)، `Common/` (QueryMonitor). بقي `Db.cs` و~30 DAL للجداول في الجذر، ومجلد `LeaveManagement/` كما هو.
- **صفر تغيير في الكود:** الأسماء (Namespaces) بقيت `HR.DAL`، وwildcard csproj يترجم المواقع الجديدة تلقائيًا — لا تعديل csproj ولا تغيير في أي واجهة عامة.
- **اختبار:** مقارنة المحتوى (renames نقيّة). **التراجع:** revert واحد.

### DB1b — تقسيم DbInitializer إلى partials (`430e7fc`)

- **تغيير:** `public static class DbInitializer` (776 سطرًا) أصبح `partial` عبر ثلاثة ملفات في `Schema/`:
  - `DbInitializer.cs` — نقطة الدخول `EnsureInitialized` + توثيق الكلاس.
  - `DbInitializer.Upgrades.cs` — `ApplySchemaUpgrades` + المساعدات (EnsureCurrencyColumn, TableExists, ColumnExists, EnsureColumn, ExecuteUpgrade, EnsureIndex).
  - `DbInitializer.Script.cs` — `CreateDatabaseFile` (ADOX) + `ExecuteSchemaScript` + `SplitStatements`.
- **صفر تغيير منطقي:** الأجسام الثلاثة شرائح بايتية دقيقة من الملف الأصلي — تحقَّق **التماسك** (15 + 631 + 107 سطرًا تعيد بناء منطقة الأصل كاملة)، توازن الأقواس لكل ملف بعد تجريد النصوص والتعليقات، فحص توقيعات الأعضاء (الأعضاء الـ 11 المتوقعون بالضبط، صفر تكرار)، ومسح C#5 نظيف. كل ملف partial يحمل كتلة usings الأصلية كاملة (الـ usings غير المستخدمة ليست تحذيرًا في csproj القديم).
- **اختبار:** الفحوصات أعلاه + CI (بناء كامل + HR.Tests). **التراجع:** revert واحد.

### DB1c — تسجيل فشل التراجع في المعاملات (`bd21593`)

- **تغيير:** إغلاق ثلاثة من كتل الـ catch الفارغة الأربع عشرة (بند N5): catch التراجع الداخلي في `Db.ExecuteInTransaction` و`AccessDatabaseProvider.ExecuteInTransaction` و`PostgreSqlDatabaseProvider.ExecuteInTransaction` أصبح يربط استثناء التراجع ويسجّله عبر `Logger.LogError` بسياق خاص لكل مزوّد ("Db transaction rollback" / "Access transaction rollback" / "PostgreSQL transaction rollback").
- **آمن سلوكيًا بالبناء:** السجل يُكتب فقط على مسار الفشل القائم أصلًا، الاستثناء الأصلي ما زال يُعاد للمستدعي دون تغيير، ومسار النجاح لم يُلمس. أُضيف `using HR.Helpers;` للمزوّدين (`Db.cs` كان يملكه).
- **ترك عمدًا:** catchا `GetFactory` (استقصاء انعكاسي مبرَّر) مؤجلان لمرحلة 7؛ catchs LicenseBLL الأربعة مقصودة كمقاومة عبث؛ المواقع اليدوية الثلاثة للمعاملات (AttendanceDAL/FingerprintDAL/ScheduleDAL) صحيحة كما هي و**موثَّقة كنمط مرجعي** للكود الجديد في `DATABASE_COMPATIBILITY.md` §5.
- **اختبار:** فحوصات بنية المصدر + CI. **ملاحظة صادقة:** لم تُنفَّذ اختبارات تكامل فعلية على Access/PostgreSQL (لا قاعدة بيانات في بيئة التطوير) — واضحة في `DATABASE_COMPATIBILITY.md` §6. **التراجع:** revert واحد.

### نتائج بوابة الخروج للمرحلة الأولى

| البند | الحالة |
|---|---|
| بناء كامل + HR.Tests (CI، متوقع 135/135) | يُراقب بعد الدفع |
| صفر تغيير سلوكي في DAL | ✔ (شرائح بايتية + مسار فشل فقط) |
| فصل إنشاء المخطط عن الترقيات | ✔ (DB1b) |
| توحيد تسجيل فشل المعاملات | ✔ جزئيًا (المسارات الحرجة الثلاثة؛ GetFactory → مرحلة 7) |
| اختبار تكامل Access/PG فعلي | ✖ غير منفَّذ — بيئة بلا قاعدة بيانات (موثَّق، مؤجل للمرحلة 8) |

---

## الخطوة التالية

المرحلة الثانية (Business Logic — HR.BLL) **تنتظر موافقة المستخدم** قبل أي تنفيذ.
