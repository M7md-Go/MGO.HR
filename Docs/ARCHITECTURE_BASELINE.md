# ARCHITECTURE_BASELINE.md — MGO.HR / ModernTime 2.0 (الإصدار 2.3.8)

> **المرحلة صفر — Architecture Baseline.** تقرير فحص فعلي للمصدر (قراءة فقط، صفر تعديل على أي ملف برمجي).
> كل رقم واسم وحقيقة في هذا التقرير مُتحقَّق منه من الملفات الفعلية في المستودع، على فرع `vibe/moderntime2-phase1-audit-5a98c5` عند الكومِت `d4ed44e` (وسم `v2.3.8`).
> الفحص شمل: `ModernTime.sln` + ملفات csproj الثمانية + مراجعها + نقاط الدخول + طبقة قواعد البيانات كاملة + محركي الحضور والإجازات + النوافذ + الاختبارات + CI.

---

## 1. خريطة المشاريع (Solution الحقيقي)

`ModernTime.sln` يحتوي **8 مشاريع** بالأسماء التالية (تم التحقق من ملف الـ sln وcsproj لكل مشروع):

| المشروع | النوع | الملفات .cs | أسطر الكود | TargetFramework | يعتمد على |
|---|---|---|---|---|---|
| `HR.Entities` | Library | 72 | 2,651 | v4.8 | — (لا مراجع مشاريع) |
| `HR.Helpers` | Library | 8 | 726 | v4.8 | Entities |
| `HR.DAL` | Library | 52 | 8,860 | v4.8 | Entities, Helpers — + مرجع COM `ADOX` (إنشاء ملف Access) |
| `HR.Services` | Library | 9 | 2,718 | v4.8 | Entities, **DAL**, Helpers |
| `HR.BLL` | Library | 54 | 13,070 | v4.8 | Entities, DAL, Helpers, **Services** |
| `HR.UI` | WinExe (`ModernTime.exe`) | 94 | 27,377 | v4.8 | Entities, Services, BLL, Helpers — **لا يوجد مرجع إلى DAL** |
| `HR.Tests` | Exe | 17 | 3,886 | v4.8 | Entities, Helpers, Services, DAL, BLL, LicenseStudio |
| `LicenseStudio` | WinExe | 8 | 1,747 | v4.8 | مستقل تمامًا (لا مراجع مشاريع) |

**الإجمالي:** ≈ 61,035 سطر C# في 314 ملفًا.

### ملاحظات بيئة البناء (متحقق منها)

- **Old-style csproj** مع `<Compile Include="**\*.cs" />` — إضافة/نقل ملفات لا يحتاج تعديل csproj (ميزة مهمة لإعادة التنظيم داخل المجلدات).
- **C# 5** بحسب تنظيم المصدر (لا سلاسل الاستيفاء، ولا `?.`، ولا `out var`، ولا `nameof`). الـ CI يبني بالإعداد الافتراضي لكن قاعدة المستودع صريحة: صياغة C#5 فقط.
- **Npgsql 4.1.x يُحمَّل وقت التشغيل** (لا مرجع وقت الترجمة — CI يقوم بـ Bundle Npgsql خطوة مستقلة).
- CI: `build.yml` يبني الـ sln كاملًا Release/x86 مع `FrameworkPathOverride` لـ 4.8 ← يشغّل `HR.Tests.exe` كبوابة (exit code) ← حزم ModernTime.zip مع **leak-guard يمنع LicenseStudio.exe في مخرجات العميل** ← LicenseStudio.zip (exe + config) ← Inno Setup ← إصدار على الوسوم فقط.

---

## 2. مسؤولية كل مشروع (كما هي فعلًا في الكود، لا كما يُتمنى)

| المشروع | المسؤولية الفعلية |
|---|---|
| `HR.Entities` | كيانات المجال + DTO + نماذج المحركات (مثل `LeaveEngineModel`، `EngineCalculationInput`) |
| `HR.Helpers` | `AppContext` (الجلسة + الصلاحيات)، `Logger`، `PasswordHasher` (PBKDF2)، `TextNormalizer`، `ArabicDates`، `TimeHelper` |
| `HR.DAL` | واجهة `Db` الساكنة + المزوّدان (Access OleDb / PostgreSQL Npgsql) + المترجم + المخطط والترقيات + كل أوامر SQL |
| `HR.Services` | `AttendanceEngine` (حاسبة صرفة بلا DB) + `ZkGateway` (جهاز بصمة عبر COM late-bound) + `ExcelWriter` + `ReportEngine*` + `DashboardEngine` |
| `HR.BLL` | قواعد العمل + التحقق + الصلاحيات + سير العمل (الإجازات/الورديات/الموظفين/الترخيص/النسخ الاحتياطي…) |
| `HR.UI` | 94 نموذج WinForms مبنية بالكود (بلا Designer files) + `Theme` موحد + التنقل في `FrmMain` |
| `HR.Tests` | حزمة QA منطقية صرفة (لا قاعدة بيانات): 135 فحصًا في 14 حزمة |
| `LicenseStudio` | أداة المطوّر لإصدار التراخيص (RSA-2048؛ المفتاح الخاص خارج المستودع) |

---

## 3. Dependency Graph (متحقق من csproj + using)

```
                +--------------+
                | HR.Entities  |
                +------+-------+
          +------------+---------------+
          v            v               v
   +------------+ +----------+  +-------------+
   | HR.Helpers | | HR.DAL   |  | HR.Services |
   +-----+------+ +----+-----+  +------+------+
         |    +--------+               |
         |    v                        |
         |  HR.Services ---------------+   <- ملاحظة: Services يعتمد على DAL (انظر §6)
         |    |
         v    v
      +-----------+
      |  HR.BLL   |
      +-----+-----+
            v
      +-----------+        +---------------+
      |  HR.UI    |        | LicenseStudio | (مستقل)
      +-----------+        +---------------+
            ^
            | (مرجع لكل ما عدا HR.UI)
      +-----------+
      | HR.Tests  |
      +-----------+
```

- **لا اعتماديات دائرية** على مستوى المشاريع (متحقق من csproj).
- القاعدة المعمارية "UI ← BLL فقط" **مُطبَّقة فعليًا**: لا يوجد أي `using HR.DAL` في HR.UI (الفحص بالنص والمراجع)، و83 نموذجًا تستخدم `using HR.BLL`.

---

## 4. أهم الكلاسات والواجهات

### طبقة قواعد البيانات (HR.DAL)
- **`Db`** (static facade، 492 سطرًا): `Activate(DatabaseConfiguration)`، `CreateConnection`، `SetCommandText` (نقطة الترجمة)، `ExecuteNonQuery/ExecuteScalar/ReadList/ReadOne/Count`، معاملات مُعرَّمة `P/PDate/PBool/…`، `ExecuteInTransaction<T>`.
- **`DatabaseProviderFactory` + `IDatabaseProvider`**: `Create(DatabaseConfiguration)` / `CreateFromSavedConfiguration()` ← `AccessDatabaseProvider` (OleDb/Jet 4.0) أو `PostgreSqlDatabaseProvider` (Npgsql).
- **`IDatabaseDialect`** + `AccessDialect` / `PostgreSqlDialect`.
- **`PostgreSqlSqlTranslator`** (221 سطرًا): إعادة كتابة SQL لهجة Access ← PG وقت التنفيذ داخل `Db.SetCommandText/CreateCommand`: الأقواس `[x]` ← `"x"` (طيّ إلى lowercase)، `@@IDENTITY` ← `LASTVAL()`، `Now()` ← `now()`، `True/False` ← `TRUE/FALSE`، `TOP n` ← `LIMIT n`، علامات الاستفهام تبقى موضعية.
- **`DbInitializer`** (776 سطرًا): إنشاء مخطط Access كاملًا (بما فيه إنشاء ملف MDB عبر COM ADOX) + بذر الإعدادات + ترقيات idempotent.
- **`SchemaMigration` / `SchemaMigrationPlanner` / `SchemaMigrationRunner`**: ترحيلات مُرقَّمة بخطة (pending/applied/errors).
- **`PostgreSqlSchemaUpgrades`**: خطة ترقية PG idempotent — عقد التقارب (convergence): بعد اكتمال الترقية يجب أن تكون الخطة **صفر عبارات** (مُثبَّت باختبارات DB41–DB43). 7 جداول + 7 فهارس بذرت بها.
- مساعدات: `ConnectionFailureClassifier`، `QueryMonitor`، `ProtectedConfig` (حماية connection string)، `DbSchema` (استبطان الأعمدة/الفهارس).

### طبقة الأعمال (HR.BLL)
- **`LeaveEngine/`** (8 ملفات): `OrdinaryLeaveCalculator`، `CasualLeaveCalculator`، `SickCycleCalculator`، `EntitlementCalculator`، `PermissionCalculator`، `CarryForwardCalculator`، `LeavePolicy`، `LeaveEngineModel` — **نظيفة تمامًا**: صفر مراجع إلى `Db.` أو أي DAL (متحقق بالبحث).
- **`LeaveManagement/`** (8 ملفات): `LeaveWorkflowBLL` (الحالات + دفتر الحركات)، `LeavePolicyStore` (إصدارات السياسة)، `LeaveConflictBLL` (Block/Review)، `LeavePermissionBLL`، `PartTimeBLL`، `SickCycleBLL`، `EarlyReturnBLL`، `CarryForwardBLL`.
- **`SettingsBLL`**: كاش + مسارات حفظ مُصرَّح بها (`Save`←Settings.Manage، `SaveLeavePolicy`←Leaves.Policy، `SaveLeaveBalance`←Leaves.Adjust).
- **`AppContext.RequirePermission`** يُفحص داخل BLL في نقاط الحساسة (ليس إخفاء الأزرار فقط) — أمثلة مؤكَّدة: SettingsBLL، LeaveWorkflowBLL.Entries، FingerprintBLL.

### المحركات (HR.Services)
- **`AttendanceEngine`** (654 سطرًا، static pure): مدخل `EngineCalculationInput` ومخرج `EngineCalculationOutput` — بلا اتصال DB أو جهاز؛ يُختبَر بـ 190 فحصًا في `AttendanceEngineTests`.
- **`ZkGateway`**: COM late-bound (ProgID) لجهاز ZKTeco — فصل نظيف للاتصال بالجهاز عن المحرك.
- `ReportEngine` + `.HR/.Admin/.Helpers` و`DashboardEngine`: قراءة بيانات عبر DAL مباشرة (انظر §6).

---

## 5. نقاط دخول النظام

1. **`HR.UI/Program.cs`**: معالجات استثناء عالمية (`Application.ThreadException` + `AppDomain.UnhandledException`) ← معالج `/preview` (Debug) ← `FrmDatabaseSetup` إذا لا توجد إعدادات محفوظة ← `DatabaseSetupBLL.ActivateSavedEngine()` + `BootstrapSavedPostgreSql()` ← حلقة تسجيل الدخول ← `FrmMain` (التنقل: 44 حالة Nav).
2. **`LicenseStudio/Program.cs`**: حراس استثناء عالمية + سجل انهيار `LicenseStudio-crash.log` + `ApplySplitterLayout()` على Load (إصلاح انهيار v2.3.2).
3. **`HR.Tests/Program.cs`**: 14 حزمة اختبار بوابة CI.

---

## 6. نقاط الترابط غير الصحيحة (متحقق منها بالبحث، مرقّمة بالخطورة)

### N1 — HR.Services يعتمد على HR.DAL (الأعلى أثرًا)
`HR.Services.csproj` يرسم مرجعًا مباشرًا إلى DAL، و`ReportEngine*`/`DashboardEngine` تقرأ البيانات عبر DAL مباشرة. النتيجة: مسارات قراءة تتجاوز فحص الصلاحيات في BLL (BLL هو نقطة `RequirePermission`). مخاطرة عملية محدودة (تقارير/لوحات) لكنها تكسر مبدأ "كل قراءة بيانات للعرض تمر عبر طبقة الصلاحيات".

### N2 — SQL خام داخل HR.BLL
متحقق: `EmployeeBLL` (استعلام COUNT واحد للـ NationalId)، `DemoDataBLL` (INSERT جماعي كامل)، `BackupBLL`، `DataTransferBLL` (استدعاءات `Db.*` + SQL). هذه خدمات بنية تحتية بطبيعتها، لكنها تكسر القاعدة "لا SQL في BLL" حرفيًا — الخطر هو الانزلاق المنهجي لا العطل الحالي (الاستدعاء عبر `Db.*` يجعل الترجمة تعمل).

### N3 — الوعي بنوع المحرك داخل BLL
`DatabaseSetupBLL`، `PostgreSqlBackupRunner` (بناء أوامر pg_dump)، `BackupBLL`، `DataTransferBLL` تعرف `DatabaseEngine`/PostgreSQL. **مبرَّر وظيفيًا** (النسخ الاحتياطي عبر أدوات الخادم لا يمكن أن يكون محايدًا)، لكن يجب عزله في مكان واحد موثق حتى لا يتسرب إلى بقية BLL.

### N4 — حالة ساكنة عالمية
`Db` (connectionString + المزوّد النشط) و`AppContext` (الجلسة) و`SettingsBLL` (الكاش) — كلها static. هذا يجعل استبدال المزوّد في اختبارات التكامل صعبًا، واختبار قاعدتين موازيتين في نفس العملية غير ممكن حاليًا.

### N5 — 14 كتلة `catch` فارغة (متحقق منها سطرًا بسطر)
`LicenseBLL.cs` ×4 (تخزين التجربة المقاوم للعبث — مقصود)، `FingerprintBLL` 513، `DataTransferBLL` 463، `BackupBLL` ×2، `AccessDatabaseProvider` 147، `PostgreSqlDatabaseProvider` ×4، `SchemaMigrationRunner` 84، `PostgreSqlSchemaUpgrades` 146. بعضها مبرَّر (مسابر "جرّب ثم تجاهل")، لكنها يجب أن تُدقَّق واحدة واحدة في مرحلة الأمان لأن القاعدة الصارمة "لا إخفاء أخطاء".

### N6 — مرجع COM ADOX في HR.DAL
إنشاء ملف MDB يتطلب ADOX (COM). يعمل على CI وWindows، لكنه يقيّد انتقال DAL إلى بيئات غير Windows مستقبلًا ويجب توثيقه كقيد (لا إزالة الآن).

---

## 7. الكلاسات الكبيرة (المقاسة فعليًا، أعلى 20)

| # | الكلاس | الملف | الأسطر |
|---|---|---|---|
| 1 | DemoDataBLL | HR.BLL/DemoDataBLL.cs | 1,020 |
| 2 | FrmEmployeeEdit | HR.UI/UI/FrmEmployeeEdit.cs | 852 |
| 3 | FrmMain (LicenseStudio) | LicenseStudio/FrmMain.cs | 804 |
| 4 | ScheduleBLL | HR.BLL/ScheduleBLL.cs | 783 |
| 5 | DbInitializer | HR.DAL/DbInitializer.cs | 776 |
| 6 | FrmScheduleChanges | HR.UI/UI/FrmScheduleChanges.cs | 766 |
| 7 | FingerprintImportBLL | HR.BLL/FingerprintImportBLL.cs | 761 |
| 8 | LicenseBLL | HR.BLL/LicenseBLL.cs | 759 |
| 9 | LeaveBLL | HR.BLL/LeaveBLL.cs | 758 |
| 10 | FrmReports | HR.UI/UI/FrmReports.cs | 731 |
| 11 | AttendanceEngineTests | HR.Tests/AttendanceEngineTests.cs | 709 |
| 12 | FrmMain (HR.UI) | HR.UI/UI/FrmMain.cs | 707 |
| 13 | AttendanceEngine | HR.Services/AttendanceEngine.cs | 654 |
| 14 | FingerprintBLL | HR.BLL/FingerprintBLL.cs | 651 |
| 15 | FrmDevices | HR.UI/UI/FrmDevices.cs | 642 |
| 16 | FrmLeaves | HR.UI/UI/FrmLeaves.cs | 632 |
| 17 | UserBLL | HR.BLL/UserBLL.cs | 592 |
| 18 | ReportEngine.HR | HR.Services/ReportEngine.HR.cs | 586 |
| 19 | FrmLookupManager | HR.UI/UI/FrmLookupManager.cs | 564 |
| 20 | FrmDashboard | HR.UI/UI/FrmDashboard.cs | 533 |

**قراءة المسؤوليات (لا تفترض التقسيم لمجرد الحجم):**
- `ScheduleBLL` (783): تحميل/حفظ الشهر + قفل/فتح + تحقق الخلايا + دورة اعتماد (Submit/Approve/Reject) + قوالب التوزيع (Rotation) + كشف التجاوزات — **5 مسؤوليات حقيقية** في كلاس واحد؛ مرشَّح واضح للفصل (Validation/Approval/Locking) في المرحلة الخامسة.
- `DemoDataBLL` (1,020): توليد بيانات تجريبية + استدعاءات `Db.*` مباشرة — أداة صيانة، خطرها منخفض، أولويتها في التقسيم منخفضة.
- `DbInitializer` (776): إنشاء + بذر + ترقية في ملف واحد — فصل "المخطط الأساسي" عن "الترقيات" هو أول بند في مرحلة قواعد البيانات.
- `LeaveBLL` (758): CRUD + سياسة + توثيق عبر DAL مباشرة — حجمه مقبول لكن تنظيمه في مجلد `Leaves/` مطلوب في المرحلة الثانية.
- `AttendanceEngine` (654): حجمه كبير لكنه **حاسبة صرفة واحدة المسؤولية** — لا يُقسَّم في هذه الخطة إلا لتنظيم داخلي غير مدمِّر.

---

## 8. الكود المكرر

1. **دوال `Map` في DAL**: نمط `private static T Map(DbDataReader)` لكل جدول — `LookupDAL` ×8، `ScheduleDAL` ×6، `AttendanceDAL` ×5، `LeaveDAL` ×4… (نمط معروف ومقبول في C#5 بلا ORM؛ لا يُمسّ إلا في فرصة موثقة).
2. **هيكل شاشات التصفح**: نحو 30 نموذج `Frm*` تتبع نفس الهيكل (شريط أدوات + شبكة + بحث + طباعة عبر `GridPrintHelper` + `Theme.StyleGrid/StyleHeader`). التخفيف ممكن عبر فئة أساس أو مساعدات إضافية، مع الحفاظ على أسماء الأحداث.
3. يوجد توثيق سابق: `Docs/DUPLICATION_ANALYSIS.md` و`Docs/MULTI_DB_ANALYSIS.md` — تُستكمل لا تُكرَّر.

---

## 9. طريقة اختيار قاعدة البيانات (كما تعمل فعلًا)

1. `DatabaseEngine` enum: `Access=0`، `PostgreSqlLocal=1`، `PostgreSqlNetwork=2`.
2. أول تشغيل: `FrmDatabaseSetup` ← `DatabaseConfigurationStore` يحفظ الإعدادات (محمية عبر `ProtectedConfig`).
3. `DatabaseProviderFactory.CreateFromSavedConfiguration()` ← `IDatabaseProvider` مناسب ← `Db.Activate(configuration)` تضبط الحالة الساكنة (`_postgreSqlActive`، connection string).
4. كل عبارة تمر عبر `Db.SetCommandText/CreateCommand` ← عند PG تُترجم عبر `PostgreSqlSqlTranslator` — **نقطة الترجمة مركزية واحدة** (قوة معمارية أساسية في هذا الكود).
5. المخطط: Access = `DbInitializer` (idempotent seeds) + إنشاء ملف عبر ADOX؛ PG = `PostgreSqlSchemaUpgrades` (عقد التقارب 0/29/0) + `SchemaMigrationRunner` للترحيلات المُرقَّمة.
6. النسخ الاحتياطي: Access = نسخ ملف؛ PG = `pg_dump/pg_restore` عبر `PostgreSqlBackupRunner` (أوامر منشأة بلا تشغيل صامت).

---

## 10. الفروق بين Access وPostgreSQL (كما يعالجها الكود)

| المحور | Access | PostgreSQL | المعالجة الحالية |
|---|---|---|---|
| المزوّد | OleDb (Jet 4.0) | Npgsql 4.1.x (runtime) | `IDatabaseProvider` ×2 |
| الهوية بعد الإدراج | `@@IDENTITY` | `LASTVAL()` | مترجم مركزي |
| أعلى n | `SELECT TOP n` | `LIMIT n` | مترجم مركزي |
| المعرفات | `[Brackets]` | `"lowercase"` | مترجم مركزي (طيّ lowercase) |
| القيم المنطقية/التاريخ | True/False، Now() | TRUE/FALSE، now() | مترجم مركزي |
| إنشاء المخطط | ADOX COM + DbInitializer | SQL idempotent (IF NOT EXISTS) | مساران بذر |
| الترقيات | ترقيات idempotent داخل DbInitializer | خطة تقارب (0/29/0 مثبتة باختبارات) | عقد موثّق |
| النسخ الاحتياطي | نسخ الملف | pg_dump/pg_restore | مبرَّر الاختلاف |
| حساسية الحالة | لا | نعم (المعرفات lowercase بعد الطيّ) | مترجم |
| التواريخ | OleDate عبر PDate | PDate موحّد | معاملات مُعرَّمة موحدة |

> **القاعدة الحاكمة:** كود DAL يكتب لهجة Access، والمترجم يحوّلها لـ PG. أي SQL جديد يجب أن يكتب بنفس اللهجة ويُختبر على المحركين — هذا هو النمط الذي يجب ألا يُكسر في أي مرحلة.

---

## 11. نقاط الضعف الأمنية (فحص أولي، متحقق)

1. **14 catch فارغة** (§6-N5) — تحتاج تدقيقًا: هل تخفي فشلًا أمنيًا أم مجرد مسابر اختيارية؟
2. **كلمات المرور**: `PasswordHasher` PBKDF2 (Rfc2898، 10,000 تكرار، ملح 32 بايت عشوائي لكل كلمة مرور، الصيغة `PBKDF2$<iters>$<hash>`) مع ترقية شفافة من v1 (SHA-256 legacy) بعد أول دخول — **حالة جيدة**؛ رفض v1 بعد فترة سماح قرار مستقبلي بحاجة موافقة.
3. **الصلاحيات**: `AppContext.RequirePermission` داخل BLL في نقاط الحساسة + 9 صلاحيات إجازات + مسارات SettingsBLL. **غير موجود**: تقييد حسب الإدارة/القسم (موثّق كنقص في LeaveEngineReport §H).
4. **الترخيص**: RSA-2048 (مفتاح عام فقط في `LicenseKeys.cs` — تحقّقنا أن الخاص غير موجود في المستودع) + تجربة 15 يومًا بمخزن مزدوج مقاوم للعبث. سطر الحماية: تعديل الواجهة لا يتجاوز `LicenseBLL.Evaluate()` في نقطة الإقلاع.
5. **connection string محمي** عبر `ProtectedConfig` — يُدقَّق في مرحلة الأمان.
6. **سجل التدقيق**: `AuditBLL.Log` يستخدم في العمليات الحساسة (اعتماد/ترحيل/ترحيل أرصدة/إعدادات). التغطية غير شاملة لكل عمليات الحذف — قائمة تدقيق في المرحلة السابعة.
7. كل الاستعلامات عبر معاملات `Db.P*` المُعرَّمة (لا دمج نصوص مدخلات) — **حالة جيدة**.

---

## 12. حالة الاختبارات الحالية (متحقق منها من المصدر)

- **135 فحصًا** في 14 حزمة (TestRunner/Check harness، لا قاعدة بيانات). عدد التأكيدات الفعلي لكل حزمة: `AttendanceEngineTests` 190، `DatabaseConfigTests` 82، `LicenseStudioTests` 83، `LeaveEngineTests` 84، `LeaveWorkflowTests` 81، `LicenseTests` 40، `LeaveOpsTests` 27، `PostgreSqlSchemaUpgradesTests` 26، `PasswordHasherTests` 26، `DataTransferTests` 20، `PostgreSqlSqlTranslatorTests` 22، `DatabaseSetupBllTests` 23، `DalSignatureTests` 16، `MonthLockTests` 15.
- **بوابة CI**: exit code من `HR.Tests.exe` يفشل البناء.
- **ما لا تغطيه الاختبارات (صريح):**
  1. **اختبارات تكامل حقيقية على Access وPostgreSQL** — غير موجودة (CI بلا قواعد بيانات؛ اختبارات منطقية فقط). هذا أكبر ثغرة تغطية ومرشّح المرحلة الثامنة.
  2. `ScheduleBLL` (التحقق/الاعتماد/التوزيع) — تغطية ضئيلة (MonthLock فقط).
  3. `FingerprintImportBLL` (تحليل الملفات/الأعمدة/التكرار) — لا اختبارات خاصة.
  4. منطق النوافذ (RTL/التنقل) — بلا تغطية (طبيعي لـ WinForms، يُوثَّق فقط).
  5. مسار `LeaveBLL.Create/Approve` الكامل كتكامل (الناسيج مغطاة عبر اختبارات منطقية).

---

## 13. المخاطر المحتملة (قبل أي إعادة هيكلة)

| # | الخطر | الاحتمال | الأثر | التخفيف في الخطة |
|---|---|---|---|---|
| R1 | تعديل `Db` الساكنة يكسر اختيار المزوّد وقت التشغيل | متوسط | عالٍ | مرحلة DB تُبقي `Db` واجهة توافقية وتنقل التفاصيل للداخل |
| R2 | ترجمة SQL المركزية: أي SQL جديد بلهجة غير Access يفشل على PG فقط (CI لا يكشفها) | متوسط | عالٍ | قاعدة كتابة موثقة + اختبارات تكامل (مرحلة 8) |
| R3 | HR.UI لا يُبنى محليًا (البناء على CI فقط) — أخطاء النوافذ تُكتشف متأخرة | مؤكد حاليًا | متوسط | بقاء قاعدة "BLL wrappers للوصول" + فحوص Python قبل كل دفع |
| R4 | csproj wildcards: نقل ملف آمن، لكن إعادة تسمية نوع عام تكسر 94 نموذجًا | متوسط | عالٍ | حظر إعادة تسمية Public APIs؛ wrappers توافقية فقط |
| R5 | empty catches تخفي فشل الترقية/الاتصال | منخفض | عالٍ | تدقيق كتلة-كتلة في مرحلة الأمان مع logging |
| R6 | ساكنة Db/AppContext تمنع اختبار قاعدتين في عملية واحدة | مؤكد | متوسط | مرحلة DB قد تُدخِل scope داخلي دون كسر API |
| R7 | ADOX COM قيد بيئي على DAL | منخفض | منخفض | توثيق؛ لا إزالة |
| R8 | أي تغيير في قواعد الإجازات/الحضور دون موافقة | — | جسيم | كل مرحلة لاحقة مقفلة بموافقة المستخدم |

---

## 14. قائمة أولويات التحسين (الملخص التنفيذي)

1. **(DB-1)** فصل "إنشاء المخطط الأساسي" عن "الترقيات" في `DbInitializer` وتوثيق مسارين واضحين.
2. **(DB-2)** توحيد إدارة المعاملات والأخطاء داخل `Db` (فعلًا `ExecuteInTransaction` موجود؛ تعميمه على مسارات DAL اليدوية) وتوحيد Logging عند فشل الاتصال عبر `ConnectionFailureClassifier`.
3. **(DB-3)** إزالة أنواع OleDb من الواجهات العامة حيث يمكن (الوضع الحالي أصلاً شبه نظيف: الاستخدام عبر `DbConnection/DbCommand`).
4. **(BLL-1)** نقل الاستعلامات النصية من `EmployeeBLL`/`DemoDataBLL` إلى DAL أو عزلها في ملفات Sql موثقة.
5. **(BLL-2)** تنظيم HR.BLL في مجلدات `Leaves/ Attendance/ Schedules/ Permissions/ Reports/ Common/` بلا نقل Public APIs.
6. **(SVC-1)** عزل قراءة بيانات التقارير/اللوحات عن DAL (عبر BLL أو خدمات مصرَّح بها) — حل N1.
7. **(SVC-2)** تنظيم HR.Services في مجلدات `Attendance/ Fingerprint/ Excel/ Reports/ Dashboard/ Common/`.
8. **(LEAVE-1)** رسم مخطط انتقالات حالة طلب الإجازة الفعلية (Pending→Approved→Posted→Cancelled) من `LeaveWorkflowBLL` + اختبارات Regression على المحركين.
9. **(SCH-1)** فصل تحقق/اعتماد/قفل الجداول الشهرية عن `ScheduleBLL` (داخل المجلدات، بلا مشاريع جديدة).
10. **(UI-1)** تدقيق النوافذ الأربعة الكبيرة (FrmEmployeeEdit/FrmScheduleChanges/FrmReports/FrmMain) — نقل Validation المنكشفة إلى BLL حيث توجد فعلًا.
11. **(SEC-1)** تدقيق الـ 14 catch فارغة + تغطية التدقيق على عمليات الحذف + توثيق قواعد الصلاحيات.
12. **(TEST-1)** اختبارات تكامل Access/PostgreSQL (قابلة للتشغيل محليًا + PostgreSQL عبر CI service container إن وافقت على إضافة خطوة).

---

## 15. ما تم فحصه وما لم يُفحص (الصدق الكامل)

**تم فحصه فعليًا:** ModernTime.sln، ملفات csproj الثمانية (المراجع/TargetFramework/OutputType/COM)، Program.cs للمشروعين التنفيذيين، Db.cs وDatabaseProviderFactory وIDatabaseDialect وPostgreSqlSqlTranslator وDbInitializer وDbSchema وSchemaMigration* وPostgreSqlSchemaUpgrades (بنيتها وعقد التقارب)، المزوّدان، محرك الإجازات (LeaveEngine 8 ملفات نظيفة من Db) وLeaveManagement وLeaveWorkflowBLL (الحالات والدفتر)، AttendanceEngine وZkGateway، SettingsBLL وAppContext وPasswordHasher وAuditBLL وLicenseKeys، أحجام كل الملفات (wc -l كامل)، فحص `using HR.DAL` في UI (صفر)، فحص SQL في BLL، فحص empty-catch آلي (14)، بنية الاختبارات الـ14 والعدّادات، build.yml.

**لم يُفحص سطرًا-سطرًا (ويُذكر صراحةً):** محتوى النوافذ الـ94 واحدًا واحدًا (فُحصت الأحجام والأنماط العامة فقط)، محتوى ملفي المخطط `Database/ModernTime_Schema.sql` و`Database/PostgreSQL_Schema.sql` حقلًا حقلًا، سلوك ZkGateway مقابل جهاز حقيقي، تشغيل فعلي للنظام أو لقاعدة بيانات حقيقية (بيئة القراءة فقط).
