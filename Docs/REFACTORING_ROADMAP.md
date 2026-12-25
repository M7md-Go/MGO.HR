# REFACTORING_ROADMAP.md — MGO.HR 2.3.8 — خطة الإعادة الهيكلية التدريجية

> مبنية على `Docs/ARCHITECTURE_BASELINE.md` (المرحلة صفر). مرتبة حسب **الخطورة ← الاعتماديات ← القيمة**.
> القواعد الحاكمة لكل مرحلة (من الماستر برومبت، لا استثناء): لا مشاريع جديدة، لا ترقية .NET/C#، لا ORM، بلا كسر Public APIs (wrappers توافقية عند الحاجة)، لا حذف بيانات/مخطط بلا Migration موثقة، لا أخفاء أخطاء، بلا ادعاء نجاح اختبار لم يُشغَّل، الوصول لقاعدة البيانات من UI عبر BLL فقط، **كل مرحلة تتوقف عند بوابة موافقة المستخدم قبل الانتقال للتالية.**

## ترتيب التنفيذ المرشَّح والمنطق

```
المرحلة 1: قواعد البيانات (HR.DAL)      ← الأساس: كل ما بعدها يقف عليها (أعلى خطورة، أعلى أثر)
المرحلة 2: منطق الأعمال (HR.BLL)        ← بعد استقرار DAL (تنظيم + عزل SQL)
المرحلة 3: الخدمات والمحركات (HR.Services) ← بعد BLL (حل ترابط Services→DAL)
المرحلة 4: إدارة الإجازات               ← عالية الحساسية؛ تعتمد على 1+2+3
المرحلة 5: الجداول الشهرية والورديات     ← بعد استقرار الحضور والإجازات
المرحلة 6: الواجهات (HR.UI)             ← آخر شيء؛ بعد استقرار كل الطبقات تحتها
المرحلة 7: الأمان والصلاحيات            ← تدقيق مستعرض (يمكن تنفيذ تدقيقها الأولي بالتوازي مع 2)
المرحلة 8: الاختبارات والاستقرار        ← مستمر عبر كل المراحل + ذروة نهائية
```

---

## المرحلة 1 — Database Layer Refactoring (HR.DAL)

**الهدف:** فصل الاتصال عن التنفيذ، فصل اختيار المزوّد عن مستودعات البيانات، توحيد المعاملات والأخطاء، فصل إنشاء المخطط عن الترقيات — **بلا تغيير أي اسم جدول أو عمود وبلا فقد بيانات.**

**الملفات المستهدفة:** `Db.cs` (492)، `DbInitializer.cs` (776)، `DatabaseProviderFactory.cs`، `AccessDatabaseProvider.cs`، `PostgreSqlDatabaseProvider.cs`، `IDatabaseDialect.cs` + الملهما، `SchemaMigration*.cs`، `PostgreSqlSchemaUpgrades.cs`، `ConnectionFailureClassifier.cs`، `QueryMonitor.cs`.

**نطاق التنفيذ (أصغر نطاق ممكن):**
1. فصل `DbInitializer` إلى مجلدات `Schema/` (إنشاء أساسي) و`Migrations/` (ترقيات) مع الاحتفاظ بكل الأسماء العامة.
2. توحيد المعاملات: تعميم نمط `ExecuteInTransaction<T>` على مسارات DAL اليدوية التي تفتح معاملات يدويًا.
3. توحيد Logging عند فشل الاتصال عبر `ConnectionFailureClassifier` (لا رسائل مبتورة، لا ابتلاع).
4. تنظيم المجلدات المقترح: `Abstractions/ Providers/ Access|PostgreSql/ Connections/ Transactions/ Sql/ Migrations/ Schema/ Common/` (نقل ملفات آمن بفضل wildcards).
5. تقليل تسرب OleDb من الواجهات العامة تدريجيًا (الوضع الحالي شبه نظيف — الاستخدام عبر `System.Data.Common`).

**اختبارات مطلوبة:** Insert/Update/Delete/Select/Transactions/Rollback/Unique/Null/DateTime/Arabic/Parameterized **على المحركين فعليًا** — تُنفَّذ محليًا أولًا (بيئة CI حاليًا بلا قواعد بيانات؛ يُصرَّح بهذا في تقرير المرحلة).

**بوابة الخروج:** بناء كامل + QA 135 على الأقل + اختبارات تكامل منفَّذة فعليًا (أو موثقة كغير منفَّذة مع السبب) + `DATABASE_COMPATIBILITY.md` + `DEPENDENCY_MAP.md`.

**Rollback:** كومِت قبل المرحلة + عدم حذف أي ملف (نقل فقط)؛ الرجوع = revert كومِتات المرحلة.

---

## المرحلة 2 — Business Logic Refactoring (HR.BLL)

**الهدف:** تنظيم المسؤوليات داخل المشروع الحالي بلا مشاريع جديدة وبلا كسر واجهات النوافذ.

**نطاق التنفيذ:**
1. مجلدات: `Leaves/ (Requests/Approvals/Balances/Calculators/Policies/Validation)`, `Attendance/`, `Schedules/`, `Permissions/`, `Reports/`, `Common/`, `Employees/` — نقل ملفات + محافظة على الـ Namespaces العامة الحالية (توافق).
2. نقل SQL الخام من `EmployeeBLL` (استعلام COUNT) و`DemoDataBLL` (INSERT جماعي) إلى DAL أو ملفات Sql موحدة.
3. فحص الكلاسات ذات الأولوية **سلوكيًا قبل أي تقسيم**: `ScheduleBLL`، `LeaveBLL`، `LeaveWorkflowBLL`، `FingerprintImportBLL`، `LicenseBLL`، `DemoDataBLL` — التقسيم فقط حيث تثبت تعدد المسؤوليات (المرشح الواضح حاليًا: `ScheduleBLL` — يُفصَّل في المرحلة 5، لا هنا).
4. توحيد `BusinessException`/`Logger` كنمط خطأ واحد في كل BLL.

**بوابة الخروج:** بناء + QA + مراجعة Diff: صفر تغيير في سلوك أي دالة عامة + `BUSINESS_RULES.md` (توثيق القواعد كما هي).

---

## المرحلة 3 — Services & Engines Refactoring (HR.Services)

**النطاق:**
1. مجلدات: `Attendance/ (Engine/Calculators/Services)`, `Fingerprint/ (ZKTeco/Import)`, `Excel/`, `Reports/`, `Dashboard/`, `Common/`.
2. **حل N1**: مسارات قراءة `ReportEngine*`/`DashboardEngine` من DAL تُوجَّه عبر BLL أو خدمات مصرَّح بها (دون تغيير النتائج — مقارنة مخرجات قبل/بعد).
3. فصل خطوات استيراد البصمة (`FingerprintImportBLL`): كشف/تحليل/مطابقة أعمدة/تحقق/معاينة/تكرارات/إدخال/سجل — تنظيم داخلي بلا تغيير السلوك.
4. `AttendanceEngine`: يبقى محركًا صرفًا (لا تقسيم مدمِر؛ تنظيم داخلي فقط إن لزم) — **قواعد الحضور لا تُمسّ دون تحليل وموافقة.**

**بوابة الخروج:** بناء + QA + مقارنة مخرجات المحرك على نفس المدخلات (قبل/بعد) متطابقة.

---

## المرحلة 4 — Leave Management Refactoring (عالية الحساسية)

**النطاق:**
1. رسم **State Transition Diagram** الفعلي من `LeaveWorkflowBLL`: Pending → Approved → Posted → Cancelled (+ Rejected) — توثيق الانتقالات المسموحة والرافض كما هي **بلا تغيير معاني الحالات**.
2. خريطة مسؤولية كل كلاس في `LeaveEngine/` و`LeaveManagement/` (البنية الحالية نظيفة — التحسين تنظيم وتوثيق واختبار أكثر من إعادة كتابة).
3. اختبارات Regression: منع الخصم المزدوج، منع الترحيل المزدوج، عكس الإلغاء، العودة المبكرة، التداخلات، الأرصدة، الترحيل، سياسات الإجازات، إصدار السياسة وقت الطلب، المرضيات/الدورات، العمل الجزئي، الصلاحيات — **على Access وPostgreSQL** (مقارنة نتائج).
4. بقاء دفتر `LeaveLedger` مصدر الحركات (append-only) والمعاملات الذرية وآليات Idempotency كما هي.

**بوابة الخروج:** تقرير حالة مستقلة + `State Transition Diagram` موثق + اختبارات Regression منفَّذة فعليًا.

---

## المرحلة 5 — Schedules Refactoring

**النطاق:** فصل داخل HR.BLL: `Schedule Calculation / Validation / Persistence / Approval / Locking` من `ScheduleBLL` (783 سطرًا — 5 مسؤوليات مؤكدة) بلا مشاريع جديدة وبلا تغيير قواعد التوزيع أو ساعات العمل. `FrmMonthlySchedule.*` (partial files موجودة) تبقى كما هي إلا لتتبع التقسيم.

**بوابة الخروج:** بناء + QA + اختبارات MonthLock/Validation موسعة + موافقة صريحة إن ثبت أن أي سلوك توزيع سيتغير (والافتراضي: لا يتغير).

---

## المرحلة 6 — UI Refactoring (HR.UI)

**النطاق:** النوافذ الأربع الكبيرة (`FrmEmployeeEdit` 852، `FrmScheduleChanges` 766، `FrmReports` 731، `FrmMain` 707): نقل Validation المنكشفة إلى BLL، منع أي SQL (غير موجود حاليًا — يُحفظ الصفر)، توحيد رسائل الخطأ، تحسين العمليات الطويلة. **بلا إعادة تصميم كاملة، مع الحفاظ الكامل على RTL والعربية وتجربة المستخدم.**

**بوابة الخروج:** بناء CI كامل (النوافذ تُبنى على CI فقط — الخطر R3) + مراجعة يدوية للنوافذ المتأثرة + بقاء أسماء الأحداث/الأدوات.

---

## المرحلة 7 — Security & Permissions

**النطاق:**
1. تدقيق الـ 14 catch فارغة واحدة-واحدة: أضِف Logging أو علِّل المقصودية كتابعيًا (قائمة القرارات في تقرير المرحلة).
2. تدقيق تغطية `AuditBLL.Log` على كل عمليات الحذف/التعديل الحساسة (قائمة فجوات + سد بموافقة).
3. مراجعة `ProtectedConfig`، إدارة الجلسة (`AppContext`)، عدم تسجيل أسرار في Logger، تحقق الصلاحيات داخل BLL في كل نقطة حساسة (فحص شامل `RequirePermission` مقابل كل عمليات الكتابة).
4. تقييد الإدارة/القسم: غير موجود حاليًا — **يُبنى فقط بعد موافقة صريحة** (قرار تصميمي مستقل).

**بوابة الخروج:** تقرير أمني محدَّث (`Docs/SECURITY_REVIEW.md` يُستكمل) + صفر تغيير يمنع مستخدمين شرعيين بلا خطة انتقال.

---

## المرحلة 8 — Testing & Stabilization (HR.Tests)

**النطاق:**
1. اختبارات تكامل حقيقية: Access (محليًا؛ Jet OLEDB غير متاح على CI Linux) وPostgreSQL (محليًا + مرشَّح لإضافة `services: postgres` في CI بموافقة المستخدم على تعديل build.yml).
2. تغطية الفجوات المرصودة: `ScheduleBLL`، `FingerprintImportBLL`، مسارات `LeaveBLL` كاملة، DAL/Transactions/Arabic/DateTime.
3. Regression: مقارنة سيناريوهات ممثلة قبل/بعد كل مرحلة سابقة.
4. `TESTING_STRATEGY.md` + تحديث `CHANGELOG_REFACTORING.md`.

**قاعدة صارمة:** كل اختبار يُبلَّغ عنه ناجحًا يجب أن يكون قد شُغِّل فعليًا؛ ما تعذّر تشغيله بيئيًا يُذكر صراحة كاختبار غير منفَّذ.

---

## التوثيق المطلوب لكل مرحلة (مطابق للماستر برومبت)

| الوثيقة | تُنتَج في |
|---|---|
| `ARCHITECTURE_BASELINE.md` | المرحلة صفر (منجزة) |
| `REFACTORING_ROADMAP.md` | المرحلة صفر (هذا الملف) |
| `DEPENDENCY_MAP.md` | نهاية المرحلة 1 (ويُحدَّث عند كل مرحلة) |
| `DATABASE_COMPATIBILITY.md` | المرحلة 1 (+ تحديثات 4 و8) |
| `BUSINESS_RULES.md` | المرحلة 2 |
| `TESTING_STRATEGY.md` | المرحلة 8 (+ بذرة في 1) |
| `CHANGELOG_REFACTORING.md` | يُنشأ من المرحلة 1 ويُحدَّث في كل مرحلة |
| تقرير مستقل لكل مرحلة (15 بندًا حسب القالب) | نهاية كل مرحلة |

## Definition of Done (لكل مرحلة، بلا استثناء)

- [ ] فحص التعديلات الفعلية (Diff) + الحفاظ على الوظائف وBusiness Rules.
- [ ] بناء ناجح لكل المشاريع المتأثرة + QA (135+ حاليًا) ناجحة.
- [ ] اختبار Access وPostgreSQL عند تأثر DAL/المخطط (أو توثيق عدم التنفيذ وسببه).
- [ ] مراجعة الصلاحيات والعمليات الحساسة + توثيق التغييرات وRollback.
- [ ] صفر حذف/تغيير سلوك قائم دون موافقة صريحة من المستخدم.
- [ ] بوابة موافقة المستخدم قبل الانتقال للمرحلة التالية.

## الفروع المقترحة (حسب الماستر برومبت + قاعدة المستودع)

`refactor/architecture-baseline` (المرحلة 0)، `refactor/database-layer`، `refactor/business-logic`، `refactor/services-engines`، `refactor/leave-management`، `refactor/ui`، `refactor/testing-stabilization` — ملاحظة التشغيل الحالي: العمل جارٍ على فرع `vibe/moderntime2-phase1-audit-5a98c5` (PR #1) بلا دمج إلى master؛ تُنفَّذ مراحل إعادة الهيكلة على نفس الفرع أو فروع منه حسب قرار المستخدم.

## ما ينتظر قرار المستخدم قبل المرحلة 1

1. الموافقة على خطة المرحلة 1 أعلاه (أو تعديل أولوياتها).
2. هل تُنفَّذ المراحل على فرع العمل الحالي (PR #1) أم على فروع `refactor/*` جديدة منه؟
3. الموافقة المبدئية على إضافة PostgreSQL service إلى CI في مرحلة الاختبارات (مرحلة 8/1) — تعديل build.yml.
4. Access integration tests ستُنفَّذ محليًا فقط (Jet غير متاح في CI) — هل يُقبل ذلك كقيود موثقة؟
