# دعم تعدد قواعد البيانات — تحليل البنية الحالية، التوافق، والتصميم (Phase M1)

> وثيقة المرحلة الأولى من إضافة «دعم تعدد قواعد البيانات والنشر الآلي».
> كل رقم في هذه الوثيقة مأخوذ من فحص فعلي للكود بتاريخ إعداد الوثيقة (فرع العمل `vibe/moderntime2-phase1-audit-5a98c5`).
> لا يُنفَّذ أي تغيير بنيوي قبل اعتماد المالك لقرار §3.4.

---

## §1 تحليل البنية الحالية (تقرير تحليل البنية — المخرج 1)

### 1.1 سطح تلامس OleDb (نقاط الاتصال بقاعدة البيانات)

| الموقع | الحجم | الدور |
|---|---|---|
| `HR.DAL/Db.cs` | ~270 سطرًا | الواجهة المركزية: `CreateConnection`, `P/PDate/PBool/...`, `ExecuteNonQuery/ExecuteScalar/ReadList/ReadOne/Count`, `ExecuteInTransaction<T>`, `CoreTablesExist` |
| باقي HR.DAL | 26 ملفًا (إجمالي HR.DAL ≈ 5,495 سطرًا) | كلها تستخدم `OleDbConnection/OleDbCommand/OleDbDataReader/OleDbParameter` — إما عبر `Db` أو مباشرة داخل المعاملات |
| `HR.BLL/DemoDataBLL.cs` | 3 مواقع | أوامر مباشرة داخل `Db.ExecuteInTransaction<object>(delegate(OleDbConnection, OleDbTransaction))` |
| `HR.BLL/BackupBLL.cs` | موضع واحد (سطر 183–187) | `GetOleDbSchemaTable` للتحقق من سلامة ملف النسخة الاحتياطية قبل اعتمادها |
| HR.UI | **صفر** | لا SQL ولا OleDb في الواجهة (متحقق بالمسح) |

**الخلاصة:** الاعتماد على OleDb محصور فعليًا في HR.DAL + موضعين في HR.BLL — لا يوجد تسرب إلى الواجهة، وهذا يجعل التجريد ممكنًا دون إعادة كتابة الطبقات العليا.

### 1.2 جرد SQL الخاص بـ Access (أدلة بعدّ دقيق)

| البنية | المواقع | لماذا هي غير متوافقة مع PostgreSQL |
|---|---|---|
| `SELECT @@IDENTITY` | 22 (مثل `DeviceDAL.cs:105`, `EmployeeDAL.cs:314`, `ScheduleDAL.cs:272`) | غير موجودة في PG — البديل `INSERT ... RETURNING id` أو `LASTVAL()` ضمن نفس الاتصال |
| `Now()` داخل INSERT/UPDATE | 36 (مثل `ScheduleDAL.cs:76,148,160,166`) | البديل `now()` — نفس الدلالة |
| `SELECT TOP n` بدمج نصي | 16 ملفًا DAL (مثل `AuditDAL.cs:52`, `BackupDAL.cs:45`, `PenaltyDAL.cs:23`) | PG يستخدم `LIMIT n` — ويجب إيقاف الدمج النصي للرقم (تمريره معلمةً عبر `LIMIT ?` غير مدعوم في Jet؛ يُقيد في Dialect) |
| `GetOleDbSchemaTable` | 9 مواقع (Db, DbSchema, DbInitializer, BackupBLL) | فحص بنيوي خاص بالمزود — البديل `information_schema.tables` |
| ADOX `CatalogClass` | `DbInitializer.cs:483-500` | إنشاء ملف MDB فقط — لا معنى له في PG (بديل `CREATE DATABASE`) |
| دوال VBA (IIF/CDate/InStr/...) | **صفر** (متحقق) | — |
| `Format(` المكتشفة (8) | كلها أسماء دوال C# (`OvertimeBllFormat`) وليست SQL | — |

### 1.3 التهيئة والإصدار الحاليان

- بدء التشغيل: `BootstrapBLL.cs:11` → `DbInitializer.EnsureInitialized()` — يفحص وجود الملف + 4 جداول أساسية (`Db.CoreTablesExist`) ثم ينفذ `ModernTime_Schema.sql` عبارةً عبارة (`SplitStatements`).
- لا يوجد **أي** تتبع لإصدار المخطط (لا جدول Version/Migration) — الفهارس الـ 22 (DB-03) تُضمن Idempotent عند الإقلاع لقواعد البيانات القديمة (`DbInitializer.cs:364-378`).
- الحسابات المولدة: `AUTOINCREMENT` في 42 جدولًا؛ المفاتيح الأجنبية 35؛ الفهارس المسماة 23؛ بذور مرجعية 97 صفًا (Shifts 7, LeaveTypes 6, Roles 3, Permissions 40, EmployeeStatus 4, AppSettings 39, LongLeaveTypes 4 — تقريبًا).
- الإعدادات: `App.config` → `DatabasePath`/`SchemaPath` فارغان → الافتراضي `Database\ModernTime.mdb` (`AppContext.DatabasePath`).
- **لا يوجد تشفير لأي إعداد** حاليًا (لا استخدام لـ ProtectedData/DPAPI — متحقق بالمسح).
- كلمات مرور المستخدمين: PBKDF2 مُصدَّر (`PBKDF2$<iterations>$<hash>`) — لا كلمات صريحة في القاعدة.

### 1.4 الأصعب في التجريد (للأمانة الهندسية)

1. **توقيعات الطبقة DAL كلها مكتوبة بنوع OleDb** (`params OleDbParameter[]`, `Func<OleDbDataReader, T>`, `OleDbConnection/OleDbTransaction` في المعاملات و`DemoDataBLL`). التحويل إلى `DbParameter/DbDataReader` مساسٌ ميكانيكي واسع (~27 ملفًا) لكنه إلزامي لشرط «لا OleDb في طبقة الأعمال».
2. **ترقيم الصفحات بـ TOP + دمج نصي للرقم** — يجب إعادة صياغته عبر Dialect.
3. **فحوص البنية** (`GetOleDbSchemaTable`, ADOX) — خاصة لكل مزود.
4. **BackupBLL يفتح ملف MDB للتحقق من سلامته** — منطق Access خالص ينتقل إلى مزود Access.

---

## §2 متطلبات تشغيل كل وضع (المخرج 2)

| | A. Access محلي | B. PostgreSQL محلي | C. PostgreSQL شبكة |
|---|---|---|---|
| محرك | Jet OLEDB 4.0 (موجود في Windows، 32-بت) | PostgreSQL Server 10+ (يوصى 14+) **على جهاز المستخدم** | PostgreSQL Server 10+ **على سيرفر مركزي** |
| مكتبة اتصال | مدمجة بالنظام | Npgsql ضمن ملفات البرنامج | Npgsql ضمن ملفات البرنامج |
| إنشاء القاعدة | ADOX (كما هو) | `CREATE DATABASE` بصلاحيات المستخدم + `PostgreSQL_Schema.sql` + Migrations | لا يُنشأ تلقائيًا إلا بصلاحيات — عادة أنشأه DBA ثم `Initialize` |
| متطلبات التثبيت على العميل | لا شيء إضافي | لا يُثبَّت PG تلقائيًا أبدًا — التطبيق يكتشف غيابه ويعرض رابط التحميل الرسمي ويحتاج موافقة صريحة | **لا حاجة لـ PG Server أو pgAdmin على العميل** |
| تعدد المستخدمين | محدود (طبيعة MDB — سلوك حالي) | جهاز واحد | حقيقي (LAN/VPN) |
| SSL | لا ينطبق | اختياري | يدعم (`sslmode`, التحقق من الشهادة) |
| النسخ الاحتياطي | ملف MDB (كما هو — مع التحقق من السلامة) | `pg_dump`/`pg_restore` عبر Process — ممنوع نسخ ملف مجلد البيانات أثناء تشغيل الخدمة | نفس آلية B |
| الكشف التفاضلي عند الفشل | ملف غير موجود / مقفول / محرك Jet 64-بت | غير مثبت / متوقف / منفذ مغلق / فشل مصادقة / قاعدة غير موجودة / إصدار غير متوافق (تقارير عربية منفصلة لكل حالة) | تعذر الوصول / فشل مصادقة / قاعدة غير موجودة / مهلة / SSL مرفوض |

مبدأ إلزامي: **تثبيت PostgreSQL شرطٌ لبضع B فقط** — وضع A يعمل بلا أي مكوّن PG، وحزمة MGO.HR لا تُقيَّد بـ PG إطلاقًا.

---

## §3 تقرير التوافق والإصدارات (المخرج 3) + تقييم ترقية .NET 4.8

### 3.1 المتغيرات الثابتة (متحققة)

- .NET Framework **v4.0** + **Client Profile** في كل csproj (`HR.UI.csproj:14-15`, `HR.DAL.csproj:13-14`)، و`supportedRuntime` في App.config يطابقها.
- C# 5 (انضباط الكود؛ لا `LangVersion` مثبتة — الترجمة على CI بأداة أحدث تقبل C#5).
- معمارية **x86** (شرط ZKTeco SDK + Jet 4.0).
- لا مكتبات خارجية NuGet حاليًا غير حِزم مرجع الترجمة في CI.

### 3.2 مصفوفة Npgsql

| إصدار Npgsql | أدنى .NET Framework | SCRAM-SHA-256 | TLS حديث | حالة الصيانة |
|---|---|---|---|---|
| 2.2.7 (2014) | 4.0 | **لا** (md5/cleartext فقط) | قديم | متروك، بلا تصحيحات أمنية |
| 3.2.x (2017) | 4.5 | لا | جزئي | متروك |
| 4.x (4.1.x) | **4.6.1** | **نعم** (منذ 4.0) | نعم | آخر إصدارات 4.x تُستقبل إصلاحات نادرة |
| 6.x/8.x | 4.6.2+ | نعم | نعم | مدار actively |

**ملاحظة صدق:** مصفوفة الدعم الرسمية للأرقام الأخيرة (مدى إصدارات سيرفر PG المدعومة لكل إصدار Npgsql) تُراجع من وثائق Npgsql عند التنفيذ الفعلي؛ الأرقام أعلاه للحدود الجوهرية المؤكدة.

**نقطة حاسمة:** الإصدارات الحديثة من PostgreSQL (14+) تجعل **scram-sha-256 آلية المصادقة الافتراضية** — إذن Npgsql 2.2.7 على .NET 4.0 سيفشل افتراضيًا مع سيرفرات PG حديثة ما لم يُخفَّض السيرفر إلى md5 (تراجع أمني). الخيار 4.0+Npgsql2 يخالف صراحة تعليمات الإضافة («لا تستخدم إصدار Npgsql قديمًا لمجرد الحفاظ على 4.0 دون تقييم أمني»).

### 3.3 تقييم ترقية .NET Framework 4.0 → 4.8 (تقرير التأثير — قبل التنفيذ)

| الجانب | التأثير | الخطورة |
|---|---|---|
| ثنائيات التوافق | 4.8 هو نفس CLR 4.x — ترقية in-place؛ بديهيًا لا كسر لمكتبات المستخدم | منخفضة جدًا |
| الملفات المتأثرة | 7 csproj (`v4.0`→`v4.8`، حذف `TargetFrameworkProfile`)، App.config (`supportedRuntime`)، CI build.yml (حزمة مرجعية net48) | آلية ومحدودة |
| Jet OLEDB 4.0 + ADOX | لا تغيير (مكوّنات OS) | صفر |
| ZKTeco SDK | COM/x86 مستقل عن إصدار .NET — **يجب إعادة اختباره فعليًا بعد الترقية** | منخفضة (إعادة اختبار) |
| SpreadsheetML/التقارير | XML خالص — لا تأثير | صفر |
| PBKDF2/PasswordHasher | mscorlib — لا تأثير | صفر |
| C# 5 | يبقى كما هو — الترقية لا تستلزم تغيير إصدار اللغة | صفر |
| المكتسب الأمني | SCRAM-SHA-256، TLS 1.2+، مكتبة مدارة | جوهري |
| CI/الإصدار | نفس الـ workflow مع مرجعيات net48 — الاختبارات الثلاثين تعمل كنها | منخفضة |

**النتيجة:** الترقية إلى **4.8 + Npgsql 4.1.x** هي الخيار الموصى به تقنيًا وأمنيًا، وكلفتها آلية ومنخفضة، وشرطها الوحيد إعادة اختبار ZKTeco/Jet على جهاز فعلي (قائمة جاهزة في `Tools/RealMachineVerification.ps1` يُوسَّع لذلك).

### 3.4 قرار المالك — معتمَد (الخيار أ)

> **قرار المالك (مؤكّد):** الترقية إلى .NET Framework **4.8** + **Npgsql 4.1.x**.
> نفِذت الترقية: جميع المشاريع السبعة v4.8 مع إزالة Client Profile، App.config للواجه، وCI على حزمة التجميع net48 — CI أخضر 43/43 بعد الترقية و50/50 بعد M3. C# 5 بلا تغيير.
> متبقي الترقية: إعادة اختبار ZKTeco SDK وJet وWinForms على جهاز فعلي (x86).
> ملاحظة تنفيذية: PostgreSqlDatabaseProvider يحمّل Npgsql زمن التشغيل (DbProviderFactories ثم انعكاس على Npgsql.dll بجانب البرنامج) — لا مرجع ترجمة، وإصدار 4.1+ الموزّع في المثبّت مرن في M6.

> **س1 — إصدار إطار العمل لوضع PostgreSQL:**
> - **(أ) التوصية:** ترقية إلى .NET Framework **4.8** + **Npgsql 4.1.x** (أو أحدث مدعوم) — SCRAM/TLS حقيقيان ومكتبة مدارة.
> - **(ب) البديل:** البقاء على 4.0 + Npgsql 2.2.7 — يعمل فقط مع سيرفرات مهيأة md5 (PG ≤ 13 افتراضيًا) وتراجع أمني موثق.
> - وضع Access لا يتأثر بأيٍّ من الخيارين.

---

## §4 تصميم طبقة الاتصال الموحدة (المخرج 4)

### 4.1 الواجهات (HR.DAL/Abstraction)

```
IDatabaseProvider        — الاسم، النوع، TestConnection(), ServerExists()/IsLocalAvailable(),
                           CreateDatabaseIfMissing(), GetStatus() (تقارير الحالات الست في §2)
IDatabaseConnectionFactory — DbConnection CreateOpen() (DbConnection/DbCommand/DbDataReader/DbParameter/DbTransaction فقط)
IDatabaseInitializer     — CoreObjectsExist(), Initialize() (Idempotent: تشغيل مخطط المحرك + بذور شرطية)
IDatabaseDialect         — IdentitySelect SQL, Pagination(sql, limit), NowFunction(), ParameterMarker(i),
                           BoolLiteral(b), CoalesceCurrentTimestamp(), QuoteIdentifier(s)
IDatabaseMigrationService — CurrentVersion(), MigrateTo(target), السجل في SchemaVersion, منع التكرار، تسجيل Audit
```

### 4.2 التطبيقات

- **AccessDatabaseProvider** — يلفّ السلوك الحالي حرفيًا (Jet, ADOX, GetOleDbSchemaTable, `SELECT @@IDENTITY`, `TOP n`) — صفر تغيير سلوكي لوضع A.
- **PostgreSqlDatabaseProvider** — Npgsql عبر `DbProviderFactories` (تسجيل في App.config) — **بلا مرجع ترجمة صلب للنوع الداخلي**؛ كل SQL يمر عبر Dialect PG: `RETURNING`/`LASTVAL()` للهوية، `LIMIT`، `now()`، منطقيات TRUE/FALSE.
- `Db` (الواجهة الثابتة الحالية) يعاد توجيهه داخليًا إلى المصنع — **توقيعاته العامة تتوسع إلى أنواع ADO.NET الأساسية** ليعمل DAL كله على المحركين دون تكرار استعلامات.

### 4.3 خريطة اختلافات المحركين (تلتزم بها Dialect)

| المحور | Access/Jet | PostgreSQL |
|---|---|---|
| معرف الصف الجديد | `SELECT @@IDENTITY` (نفس الاتصال/المعاملة) | `INSERT ... RETURNING id` أو `LASTVAL()` |
| ترقيم الصفحات | `SELECT TOP n ...` (الرقم بدمج مقيد بصيغة رقمية) | `LIMIT n` (معلمة) |
| الوقت الحالي | `Now()` | `now()` |
| المعاملات | `?` موضعية | `?` (Npgsql يدعم الموضعية) أو `@p` |
| منطقيات | 0/1 (YESNO) | TRUE/FALSE |
| تاريخ/وقت | DATETIME | TIMESTAMP(0) |
| فحص البنية | GetOleDbSchemaTable | information_schema |
| إنشاء القاعدة | ADOX Catalog (ملف) | CREATE DATABASE (بصلاحيات) |
| التزامن | قفل صفحة/ملف (BR-20) | MVCC + مستويات عزل + إعادة محاولة |
| النسخ الاحتياطي | نسخ ملف + فحص سلامة | pg_dump/pg_restore |

ممنوع: أي SQL خاص بمحرك خارج Dialect/Provider الخاص به.

### 4.4 الإعدادات والأمان

- `DatabaseConfiguration` (App.config مشفّر + `Sec.ProtectedConfig`): كلمة مرور PG بـ **DPAPI** (`System.Security.Cryptography.ProtectedData` — CurrentUser) — لا نص صريح أبدًا، لا كلمات في Logs، تجزئة مفتاح كلمة المرور في السجلات.
- حساب تطبيق مخصص بأقل صلاحية على PG (لا superuser) — دليل الإعداد يوثق إنشاءه (دليل B/C).
- Network: `sslmode` قابل للضبط + `Trust Server Certificate` معطّل افتراضيًا، Connection Timeout قابل للضبط، Pooling مضبوط صراحة.

### 4.5 الترحيلات (Migration Manager)

- جدول `SchemaVersion` على المحركين (مضاف إلى PostgreSQL_Schema.sql الآن؛ ولـ Access كخطوة ترحيل M2 إضافية فقط).
- قائمة ترحيلات مرتبة (كل ترحيل: Up SQL لكل محرك + فحص قبول + Backout حيث آمن)، تنفيذ Idempotent، تسجيل كل عملية في Audit، **لا حذف تلقائي للجداول/البيانات أبدًا**.

### 4.6 الشاشتان

- `frmDatabaseSetup` (أول تشغيل — بوابة إلزامية قبل الدخول): اختيار النوع (Access/PG محلي/PG شبكة)، حقول ديناميكية، Test Connection، Create Database، Initialize، Save، مؤشر حالة، رسائل عربية لكل حالة فشل في §2.
- `frmDatabaseSettings` (صلاحية `Database.Manage` + تحقق BLL): تغيير النوع/الإعدادات — **لا نقل بيانات تلقائيًا، لا حذف للمحرك القديم، اختبار اتصال قبل التبديل، تحذير صريح بأن تغيير المحرك ≠ ترحيل بيانات**؛ أداة النقل المنفصلة نُفّذت في المرحلة M5 (نسخة احتياطية إلزامية، رفض الجداول الهدف غير الفارغة، وتحقق عدد السجلات بعد النقل).

### 4.7 التثبيت والتوزيع

- **MGO.HR Setup (Inno Setup)** — سكربت فعلي في `Tools/Setup/`: تثبيت ملفات ModernTime.zip، فحص/تثبيت .NET 4.8 بعد موافقة المستخدم، تضمين Npgsql (x86) مع الحزمة، اختصارات، مجلدات Data/Logs، تحديث/إصلاح/إزالة. **تثبيت PG ليس شرطًا** — صفحة Prerequisites اختيارية برابط التحميل الرسمي وفحص إصدار، بلا أي تثبيت صامت أو تعديل خدمات Windows بلا موافقة صريحة.
- أدلة مكتوبة: تثبيت PostgreSQL Server (السيرفر المحلي B)، إعداد PG للشبكة (C — حساب التطبيق، pg_hba، SSL)، دليل أجهزة المستخدمين.

---

## §5 خطة التنفيذ (نقاط فحص قبل كل مرحلة)

| المرحلة | المحتوى | بوابة الخروج |
|---|---|---|
| **M1 (هذه الوثيقة)** | تحليل + توافق + تصميم + PostgreSQL Schema كامل | اعتماد المالك لقرار §3.4 |
| **M2 (منفَّذة بالكامل بما في هذا البند)** | نواة التجريد: الواجهات + AccessDatabaseProvider (تغليف حرفي) + DatabaseConfiguration/DPAPI + إعادة توجيه Db + ترحيل التوقيعات إلى أنواع ADO.NET الأساسية — تنفيذ التوقيعات فعليًا: الـ 24 مستودعًا + DemoDataBLL على DbConnection/DbCommand/DbDataReader/DbParameter/DbTransaction، وOleDb حصريّ بـ 5 ملفات Access خاصة، واختبار انعكاسي DB26 يثبت صفر OleDb في سطح HR.BLL. **حد شفاف:** ترجمة لهجة SQL لكل مستودع (أقواس/IIf/Now()/TOP/@@IDENTITY) مرحلة قادمة — شاشات PG لم تتفعل بعد | CI build + 58/58 (تشمل DB26–DB28) — Run 46290944628 + سلوك Access كما هو |
| M3 | PostgreSqlDatabaseProvider + PostgreSQL_Schema + Migration Manager + بذور PG | CI build + اختبارات منطق Dialect/Migration + فحص بنية فعلي على جهاز |
| M4 (منفَّذة) | frmDatabaseSetup + frmDatabaseSettings + بوابة أول التشغيل + DatabaseSetupBLL + DatabaseSetupPanel + اختبارات DB21–DB25 | CI build + 55/55 + مراجعة يدوية WinForms على جهاز |
| **M5 (منفَّذة)** | النسخ الاحتياطي لـ PG: PostgreSqlBackupRunner (pg_dump مع تحقق pg_restore --list، PGPASSWORD في بيئة العملية فقط، موقع الأداة قابل للضبط) + توجيه BackupBLL بالمحرك + PreRestore قبل pg_restore --clean --if-exists + أداة نقل البيانات (AccessTransferSource + DataTransferBLL + FrmDataTransfer): PreTransfer إلزامية، رفض الجداول غير الفارغة، معاملات لكل جدول مع تحقق الأعداد ومزامنة setval للهوية + إصلاح انحدار M8: [Ident] → "ident" lowercase لمطابقة المخطط المولّد غير المقتبس | CI build + 70/70 (DB36–DB40) — Run 46294850068 + جولة نسخ/استعادة/نقل فعلية ضد سيرفر حقيي (M7) |
| **M6 (منفَّذة)** | حزمة التوزيع: خطوة CI «Bundle Npgsql 4.1.14 + 6 اعتماديات» إلى جذر الإخراج بجانب ModernTime.exe (تحميل انعكاسي من مجلد البرنامج) + نسخ PostgreSQL_Schema.sql إلى الحزمة (كان غائبًا — تهيئة PG كانت ستفشل بعد التوزيع) + Installer/ModernTimeSetup.iss (فحص .NET 4.8 ≥ 528040 برسالة عربية، مهمة اختيارية لفتح صفحة تنزيل PG بموافقة فقط، بلا تثبيت PG/خدمات، إلغاء يبقي البيانات) تُجمّع في CI عبر ISCC وتُرفق مع Release + الأدلة الثلاثة (تثبيت السيرفر / الشبكة / أجهزة العملاء) + RealMachineVerification.ps1 قسم [2b] PG (أدوات pg بنفس ترتيب البحث، pg_restore --list، TCP اختياري، قائمة تحقق) | CI build أخضر 70/70 مع تجميع Npgsql+ISCC فعلي على windows-latest — Run 46296465858 (MGO.HR-Setup.exe 3.24MB) + جولة تثبيت/تشغيل من الحزمة على جهاز فعلي (M7) |
| M7 | الاختبارات الثلاثة عشر (§6) على جهاز فعلي + مقارنة نتائج المحركين | تقرير نتائج فعلي |
| **M8 (منفَّذة)** | ترجمة لهجة SQL تلقائيًا عند التشغيل: PostgreSqlSqlTranslator (? → @pN، [x] → "x"، Now() → now()، @@IDENTITY → LASTVAL()، TOP → LIMIT، True/False → TRUE/FALSE) + Db.Activate لتوجيه الواجهة + 213 موقع Parameters.Add و13 إسناد CommandText عبر بوابات المحرك + إتاحة الشاشات على PostgreSQL | CI build + 65/65 (DB29–DB35) — Run 46292735981 + اختبار فعلي ضد سيرفر حقيي (M7) |
| **M9 (منفَّذة)** | ترقية PostgreSQL التلقائية لقواعد البيانات القائمة (الفجوة المُوَّثَّقة في إصلاحات v2.1.5: سكربت المخطط لا يُعاد على قاعدة موجودة): PostgreSqlSchemaUpgrades — فحص فعلي (information_schema + AppSettings + Permissions) → خطة بحتة BuildUpgradePlan (قابلة للاختبار) → تنفيذ بمعاملة واحدة، إضافيّ فقط (ADD COLUMN / INSERT ... WHERE NOT EXISTS)، معرفات غير مقتبسة تنطوي للمطابقة مع كتالوج المخطط المولَّد (قاعدة M8)، قائمة البذور = دلتا git للـ Schema من أساس M1 (e17cf2f) بالضبط + استدعاء من DatabaseSetupBLL.BootstrapProvider عند كل إقلاع PG | CI build + 78/78 (DB41–DB43) |

## §6 خطة الاختبارات (سيناريوهات الإضافة الثلاثة عشر)

1. Access بلا PG مثبت → يشتغل كالسابق (اختبار M2 بالـ CI: الاختبارات الثلاثون موجودة بلا PG).
2. PG محلي بعد تثبيت المحرك — 3. PG شبكة من عميل — 4. بلا شبكة — 5. توقف السيرفر — 6. كلمة مرور خاطئة — 7. منفذ خاطئ — 8. قاعدة غير موجودة — 9. قاعدة قديمة تحتاج Migration — 10. تعدد مستخدمين متزامن — 11. انقطاع أثناء الحفظ — 12. استعادة نسخة — 13. مقارنة نتائج المحركين على نفس العمليات.
- قابل للتنفيذ الآلي الآن (منطق صافٍ): Dialect (توليد SQL لكلا المحركين)، Migration ordering/idempotency، تشفير/فك DPAPI للإعدادات، تحليل حالات فشل الاتصال من الاستثناءات. البقية تحتاج جهازًا فعليًا (توثق في التقسيم الرباعي).

## §7 خريطة شروط القبول (§14 في الإضافة)

| الشرط | أين يتحقق |
|---|---|
| Access يعمل بلا PG | M2 — الحزمة لا تشترط PG |
| PG محلي/شبكة + عميل بلا Server/pgAdmin | M3/M4 + M6 (منفَّذة: Npgsql مضمّنة في الحزمة بجانب البرنامج) |
| لا OleDb متسرب إلى BLL/UI | محقق باختبار DB26 الانعكاسي التلقائي في كل تشغيل CI (58/58 — Run 46290944628) |
| لا SQL Access داخل PG Provider والعكس | Dialect + PostgreSqlSqlTranslator — الترجمة تُفشل صاريخًا عند أي بند Access لا يُترجم، واختبارات DB29–DB35 تثبت كل قاعدة |
| لا خسارة بيانات / الوظائف تعمل على المحركين | لا تغيير مخطط Access إطلاقًا؛ PG مخطط مستقل متولد عن المرجعي |
| نسخ/استعادة لكل محرك بطريقته | Access كما هو + PG pg_dump/pg_restore مع تحقق الأرشيف (M5 — منفَّذة: 70/70 Run 46294850068)؛ الجولة الفعلية المتبقية ضد سيرفر في M7 |
| لا كلمات مكشوفة | DPAPI + لا Logs (M2) |
| اختبارات تثبت كل وضع | §6 + RealMachineVerification الموسع |
