# CHANGELOG — ModernTime 2.0 Enterprise

> جميع البنود أدناه منفَّذة في الكود؛ حالة الاختبار مفصَّلة في `TEST_REPORT.md`.
> يعتمد هذا السجل على تاريخ Git (فرع `vibe/moderntime2-phase1-audit-5a98c5`).

## [2.0.0] — قيد التجهيز (Unreleased)

### Phase 1 — الفحص الشامل (تقرير فني)
- `Docs/TECHNICAL_AUDIT.md`: خريطة كاملة للمشروع (39k سطر/6 مشاريع)، مشكلات مصنَّفة
  P0/P1/P2/P3 بدليل من الكود، وخطة تنفيذ مرتبطة بالملفات الفعلية.
- **إصلاح P0 (A-01):** إعادة احتساب الحضور كانت تستخدم رقم اليوم (`DayNumber`) كمفتاح
  داخل فترات متعددة الأشهر → تعارض/كتابة خاطئة عند إعادة احتساب تتجاوز شهرًا واحدًا.
  الآن التعريف هو `EmployeeId + التاريخ الكامل` (مفاتيح `DateTime.Ticks` في
  `Dictionary<long,int>` وخلايا الجداول)، محافظًا على توافق المدخلات والمخرجات.
- مزامنة `Database/ModernTime_Schema.sql` مع فهرسات v1.5.0.

### Phase 2 — الإصلاحات الحرجة
- **S-01:** إجبار تغيير كلمة المرور الافتراضية عند أول دخول (`MustChangePassword` +
  حوار حاجب + منع الرجوع لكلمة المرور الافتراضية).
- **B-01:** النسخ الاحتياطي يتحقق من سلامة النسخة بعد النسخ (verify-after-copy) مع
  حالة `Failed` عند الفشل بدل الادعاء بالنجاح.
- **E-01:** استثناءات المحرك للأيام اليدوية محفوظة أثناء إعادة الاحتساب مع تقرير
  صريح بالأيام المحفوظة (`preservedKeys`).

### Phase 3 — إزالة التكرار
- **R-01:** توحيد فك نص الموظف على `EmployeeResolve.FromText` (مع فلترة المؤرشفين
  في `FrmScheduleChanges` كما كان سلوكها).
- **R-02:** توحيد حلقة تظليل أيام العطل الرسمية على `PublicHolidayBLL.HolidayDays`.
- **R-03:** توحيد أسماء التواريخ العربية على `ArabicDates` (استبدال ثلاث نسخ مكررة).
- **R-04:** توحيد حوار السبب على `ReasonDialog` بدل `DecideDialog` المكرر.

### Phase 3 (مكملة) — تقسيم الكلاسات الكبيرة (A-02)

- `FrmMonthlySchedule` (1594 سطرًا) → أربعة أجزاء partial: النواة (البناء والتحميل)، `.Grid.cs`، `.Editing.cs`، `.Approval.cs` — نقل حرفي كامل (45 دالة بلا فقدان/تكرار).
- `ReportEngine` (1394 سطرًا) → أربعة أجزاء partial: الحضور، `.HR.cs`، `.Admin.cs`، `.Helpers.cs` — نقل حرفي (47 دالة).
- تحسين مُبرّر في `BindGrid`: قائمة خيارات الورديات تُبنى/تُرتّب مرة واحدة بدل 31 نسخة مرتبة لكل عمود يوم (تقليل التكلفات 31× عند كل إعادة ربط).
- `ScheduleBLL` (782) أُبقي موحَّد المسؤولية وأدنى الثلاثة حجمًا — مرشّح تالٍ موثّق في TECHNICAL_AUDIT (A-02).
- P3: إزالة `using System.Collections.Generic` الزائد من `ScheduleChangeRequest.cs`.
- VirtualMode: لم يُنفَّذ عمدًا — لم يُثبت بطء (بوابة قياس أولًا: PERFORMANCE_REPORT المحدَّث)، وأعمدة ComboBox لا تتوافق مع VirtualMode أصلًا.

### Phase 4 — قاعدة البيانات والأداء
- **DB-03:** التحقق من الفهرسات الساخنة (22 فهرسًا غير فريد) على قواعد المستخدمين
  المُرقَّاة عبر `EnsureIndex` (idempotent، إضافي فقط، بلا حذف).
- `Docs/PERFORMANCE_REPORT.md`: مراجعة ثابتة صادقة + خطة قياس على جهاز حقيقي.

### Phase 5 — الحضور والاستيراد
- **E-02:** تمديد نافذة عمل يوم الراحة بعد منتصف الليل حتى
  `Att.RestCrossMidnightHours` (افتراضي 4، `0` = السلوك القديم) فقط عندما يحمل
  اليوم التالي وردية عمل غير راحة — التفاصيل والقيود في `ATTENDANCE_ENGINE.md` §6.
- **استيراد البصمات من ملفات CVL/Excel:** `FingerprintImportBLL` + `FrmFingerprintImport`
  — معاينة كاملة قبل الالتزام، تحديد الأعمدة، مطابقة الموظفين، تصنيف
  (جديد/مكرر من الجهاز/مكرر داخل الملف/غير معروف/غير صالح)، منع تكرار الاستيراد عبر
  `UQ_Log`، تسجيل `SourceFile` لكل صف، تدقيق `Fingerprint.ExcelImport`.
  المعطَّلة افتراضيًا (إعداد `Fp.ExcelImportEnabled` = 'NO' + صلاحية `Fingerprint.Import`)
  وكلاهما يُفحص داخل طبقة الأعمال. مدعوم: نص محدَّد (csv/txt) وSpreadsheetML 2003 (xml)؛
  ملفات xls/xlsx الثنائية مرفوضة صراحة (قيود بلا مكتبات خارجية).

### Phase 8 — الأمان
- **S-02 PBKDF2:** صيغة `PBKDF2$<iterations>$<hashHex>` عبر `Rfc2898DeriveBytes`
  (mscorlib، .NET 4.0)، مقارنة ثابتة الزمن، إعداد `Sec.Pbkdf2Iterations` (افتراضي
  10000)، وترقية تدريجية تلقائية للهيش القديم (SHA-256) عند الدخول الناجح — بلا
  إعادة تعيين قسرية وبلا فقد حسابات. التفاصيل في `SECURITY_REVIEW.md` §3.

### Phase 6 — الواجهات (جزئي — هذه الدفعة)
- **U-01 حالة الانشغال الموحَّدة:** إضافة `Theme.RunBusy(gate, work)` (مؤشر انتظار على
  النافذة + تعطيل الزر المُطلِق داخل try/finally) وتطبيقها على كل المعالجات الثقيلة
  المكتشفة بالدليل: إعادة احتساب الحضور (`FrmAttendanceCalc`)، النسخ/الاستعادة/الضغط
  (`FrmBackupRestore`)، تحليل/التزام الاستيراد (`FrmFingerprintImport` — يشمل مدخل
  التصفح وتغيّر خانة الترويسة)، تنفيذ الأرشفة (`FrmArchive`)، وتنظيف البيانات
  (`FrmDataCleanup`). قبلها كانت هذه العمليات بلا مؤشر انتظار وقابلة لإعادة الدخول
  بنقرة مزدوجة.
- تدقيق الواجهات: النوافذ موجَّهة أصلًا عبر `Theme` (RTL، خطوط، ترويسات، تلوين
  الحالات، حالة "لا توجد بيانات" موحَّدة) والحوارات عبر `Theme.ShowError/ShowInfo/
  Confirm` فقط — لم يُمَس أي تصميم مستقر بلا مبرر. الفحص وجد شبكتَي `FrmLeaveBalances`
  و`FrmPrintSettings` سليمتين (الأولى تغلّف `Theme.StyleGrid`، والثانية شبكة قياس
  للطباعة غير مرئية).
- **U-02 توحيد مُحدِّد الموظف في نوافذ التصفية (9 نسخ مكررة):** كانت نوافذ
  (التعديلات، إعادة الاحتساب، استثناءات الحضور، الإجازات، الإجازات الطويلة،
  المأموريات، الإضافي، الجزاءات، التقارير) تحمل نسخةً متطابقة من `ResolveEmployee`
  بأسلوب «أول مطابقة تفوز» (`PageSize = 1`) — خطر قراءة بيانات موظف خاطئ عند تطابق
  اسم، وإظهار كل السجلات حين لا يطابق النص أحدًا. الآن تُفوَّض جميعها إلى
  `EmployeeResolve.ToId` (القواعد الصارمة نفسها لنوافذ التحرير: الرمز الدقيق أولًا،
  ثم الاسم إذا كان فريدًا، مع رسالة عربية واضحة عند الغموض أو عدم التطابق عبر
  `BusinessException` تلتقطها حلقات التحميل القائمة).
- بنود الواجهة المتبقية (تصفية متقدمة، تحسينات DataGridView للبيانات الضخمة) → مرحلة قادمة؛
  الشبكات الكبيرة مُقيَّدة أصلًا (1000–2000 صف عبر `maxRows` في DAL) ولم يُرَ قياس يستدعي
  VirtualMode في هذه المرحلة.

### Phase 7 — ضمان الجودة (منفَّذة)

- مشروع اختبارات جديد `HR.Tests` (Console Exe — C# 5 / .NET 4.0 Client Profile، بدون إطار اختبارات
  خارجي) مع حِزَام مصغّر: `Check.True/Equal` + عدّاد وExit Code غير صفري عند الفشل.
- **23 اختبار محرك حضور** (`AttendanceEngine.Calculate` — منطق صافٍ بلا قاعدة بيانات): سيناريوهات
  TEST_SCENARIOS 1–12 كاملة (حضور طبيعي، سماح التأخير، الانصراف المبكر، وردية ليلية عابرة لمنتصف
  الليل، MissingPunch، Absent لخروج يتيم، بصمات مكررة، إجازة، مأمورية معفية بأسبقيتها، عطلة
  رسمية ثابتة/متكررة وعمل يوم العطلة بساعات إضافية، راحة أسبوعية وعمل يوم الراحة)، بالإضافة إلى:
  اختبار P0 لمفتاح التاريخ الكامل عبر شهرين (15/7 و15/8 بورديتين مختلفتين)، اختبارات E-02 الثلاثة
  (تمديد/تعطيل/حارس اليوم التالي)، SkipKeys، تحديد سلوك المحرك (تشغيلان = مخرجات مطابقة)،
  بصمات موظف مجهول، وردية محذوفة من الجدولة، `BadShift`، موظف بلا وردية، والإضافي يوم العمل.
- **7 اختبارات أمان** (`PasswordHasher`): توليد/تحقق PBKDF2، الصيغة المُصدَّرة، تقييد التكرارات،
  `IsLegacyHash`، تحقق هاش SHA-256 القديمة (الترقية التدريجية)، تفرد الملح، رفض هاش تالفة.
- **خطأ حقيقي كُشف وأُصلح:** `CountGaps` في `AttendanceEngine` كانت تُرجع `clusters - 1` فينتج
  استثناء `ExtraPunch` زائف لكل يوم عمل طبيعي (دخول + خروج). الإصلاح النهائي `duplicates + extraClusters`
  (مكررات داخل العنقود + عناقيد زائدة عن الزوج الطبيعي) بمواءمة مع `TEST_SCENARIOS.md` (الحالة 1
  بلا استثناءات، الحالة 8 بـ ExtraPunch عند التكرار فقط)، مع اختباري انحدار S01/S08؛ ومحاولة أولى
  (`clusters - 2`) كشفها فشل S08 في أول تشغيل CI ثم صُححت. التفصيل في TEST_REPORT §6.
- **CI:** خطوة «Run QA tests (pure logic, no database)» بعد البناء مباشرة — فشل أي اختبار يُفشل
  الـ workflow. مشروع HR.Tests لا يدخل في حزمة ModernTime.zip (Collect output يأخذ مخرجات HR.UI فقط).
- لم تُنفَّذ بعد (تحتاج جهاز Windows فعليًا): اختبارات تكامل Jet/WinForms/ZKTeco، سيناريوهات
  ScheduleBLL 13–15، قياسات الأداء على عتاد حقيقي.


### Phase 13 — تنظيف المشروع (منفَّذة)

- مسح مرجعي آلي لكل الأنواع (238) والدوال العامة في الطبقات الأربع + الخدمات، ثم تحقق يدوي لكل مرشّح.
- **حُذف بإثبات:** `HR.Entities/RolePermission.cs` — صفر مراجع في كود المشروع كله؛ جدول `RolePermissions` يُعالج بـ SQL خام في UserDAL ولم يُمَس.
- **14 دالة عامة بلا استدعاء** موثّقة في CLEANUP_REPORT §2 وأُبقيت عمدًا (القاعدة 4: ممنوع الحذف للوظيفة بمجرد عدمة استخدامها الظاهري) — قرار وظيفي للمالك.
- نظافة المستودع مُثبتة: لا bin/obj متعقبة، ترجمة wildcard في السبعة مشاريع، لا ملفات تيتمة. التفصيل في CLEANUP_REPORT.md.

### Phase 8 (مكملة) — التسليم والتحقق (منفَّذة)

- أداة التحقق على الجهاز الفعلي `Tools/RealMachineVerification.ps1` (PowerShell x86 إلزامي — تخرج برمز 2 على عملية 64-بت): تُشغّل HR.Tests، وتتحقق بنيويًا من Jet (وجود 42 جدولًا وفق Schema.sql + الفهارس الساخنة الـ 22 من DB-03 عبر GetOleDbSchemaTable)، وتوقّت 3 استعلامات ساخنة (ثلاثة تشغيلات لكل استعلام)، وتطبع قوائم الفحص اليدوي (ZKTeco / النسخ الاحتياطي والاستعادة / المقياس المطلوب لقرار VirtualMode بالأرقام)، وتخرج 0/1/2.
- `Docs/FINAL_DELIVERY_REPORT.md`: التقرير النهائي بالتقسيم الإلزامي الرباعي (منفَّذ ومُختبَر / منفَّذ غير قابل للاختبار هنا / يحتاج جهازًا فعليًا / لم يُنفَّذ مع ذكر السبب) + خريطة المخرجات.
- التوثيق: PERFORMANCE_REPORT §4 يُحيل إلى أداة القياس، وتصويب عبارة مُشوَّهة في TECHNICAL_AUDIT صف 3.
- الإصدار التشغيلي (ModernTime.zip) وRelease: ينتجهما CI تلقائيًا عند الوسم (build.yml) — قرار الوسم لِمالك المستودع.


### Multi-Database Workstream — المرحلة M1: التحليل والتصميم (منفَّذة)

- إضافة كبرى جديدة: ثلاثة أوضاع قواعد بيانات (Access محلي / PostgreSQL محلي / PostgreSQL شبكة) مع الحفاظ الكامل على وضع Access الحالي.
- `Docs/MULTI_DB_ANALYSIS.md`: تحليل البنية بأدلة معدّدة (OleDb في 27 ملف DAL + 2 BLL فقط؛ 22 × @@IDENTITY، 36 × Now()، TOP-n في 16 ملفًا، 9 × GetOleDbSchemaTable، ADOX)، متطلبات كل وضع، مصفوفة Npgsql ومعلقة SCRAM (PG14+)، تقرير تأثير ترقية .NET 4.8، تصميم طبقة التجريد (IDatabaseProvider/ConnectionFactory/Initializer/Dialect/MigrationService)، خطة M2–M7 وخريطة شروط القبول.
- `Database/PostgreSQL_Schema.sql` (738 سطرًا): مُولّد آليًا من مخطط Access المرجعي ومتحقق بمطابقة العدد (42 جدولًا + SchemaVersion، 35 FK، 23 فهرسًا، 97 بذرة مع TRUE/FALSE وnow()) — إنشاء Idempotent بـ IF NOT EXISTS، والأدنى PG 10+ (GENERATED AS IDENTITY).
- **قرار معلّق للمالك (§3.4):** إصدار الإطار لوضع PostgreSQL — (أ) 4.8 + Npgsql 4.1+ (التوصية أمنيًا) أم (ب) 4.0 + Npgsql 2.2.7 (فشل مع PG14+ الافتراضي). لا كود للمزوّدات قبل الاعتماد تأبعًا لقاعدة «تقرير التأثير قبل التنفيذ».



### Multi-Database Workstream — المرحلة M3: المزوّدان ومدير الترحيلات + ترقية .NET 4.8 (منفَّذة)

- **ترقية .NET 4.8 (قرار المالك — الخيار أ):** جميع المشاريع السبعة v4.8 وإزالة Client Profile، `HR.UI/App.config` supportedRuntime sku=v4.8، CI على حزمة التجميع net48. حل تعارض System.AppContext المحدث في 59 ملفًا عبر alias دون أي تغيير سلوكي. C# 5 كما هو. متبقي: إعادة اختبار ZKTeco/Jet على جهاز فعلي.
- الواجهات `IDatabaseProvider`/`IDatabaseConnectionFactory`/`IDatabaseInitializer`/`IDatabaseMigrationService` + `DatabaseProviderFactory` (الموضع الوحيد لتحويل DatabaseEngine ← مزوّد محدد).
- `AccessDatabaseProvider`: يغلّف سلوك Db القائم حرفيًا (فحص الجداول عبر GetOleDbSchemaTable، إنشاء الملف عبر ADOX، DDL النسخة SchemaVersion).
- `PostgreSqlDatabaseProvider`: SQL بوستغريس فقط (pg_database، information_schema، CREATE DATABASE مع ENCODING UTF8 ومعرّف مقتبس)، وتحميل Npgsql زمن التشغيل (DbProviderFactories ثم انعكاس Npgsql.dll) — بلا مرجع ترجمة وبلا إدخال إصدار ثابت في App.config.
- `SchemaMigrationRunner`: تنفيذ الترحيلات المعلّقة معالجةً كل واحدة في معاملة مع سطر إصدارها في SchemaVersion (Rollback عند الفشل، إعادة التشغيل بلا تكرار، رفض الخطة العربية من المخطّط، تسجيل في Logs).
- `ConnectionFailureClassifier`: تصنيف أخطاء الاتصال (SQLSTATE 28P01/3D000/08001، SocketException، فشل SCRAM) إلى رسائل عربية تميز: غير مثبّت/موقف، غير قابل للوصول، فشل مصادقة، قاعدة مفقودة، إصدار غير متوافق، مكتبة مفقودة — مع إخفاء الإعداد في اللوج.
- `ParameterPlaceholder` في IDatabaseDialect: رمز "?" الموضعي لـ Jet مقابل "@pN" لـ PG.
- اختبارات جديدة DB14–DB20 (7): المواضع، اختيار المزوّد، أساسيات المزوّدين، إرشاد عربي عند غياب Npgsql، تصنيف الأخطاء، المقسّم المشترك للأوامر. اجمالي الأختبارات: 50 (Run 46281617546: Passed 50, Failed 0).

### Multi-Database Workstream — المرحلة M2-core: نواة التجريد مستقلّة عن قرار الإصدار (منفَّذة)

- `HR.DAL`: `IDatabaseDialect` + `AccessDialect` (SELECT @@IDENTITY، حقن SELECT TOP n بما في ذلك SELECT DISTINCT، Now()، اقتباس [المعرّف]) + `PostgreSqlDialect` (LASTVAL()، LIMIT n، now()، اقتباس "معرّف") — بلا أي اعتماد زمن الترجمة على Npgsql (المزوّد يُحمّل زمن التشغيل عبر DbProviderFactories).
- `DatabaseConfiguration`: نموذج إعدادات المحركات الثلاثة مع تحقق صالحة برسائل عربية لكل وضع، وبناء Connection String لكل محرك (Access عبر Db.BuildConnectionString؛ PG مع Pooling=true وSSL Mode)، وToString مقنع (بلا كلمة مرور أبدًا).
- `ProtectedConfig`: تشفيرُ/فكُ الكلمات كلمات المرور بـ DPAPI CurrentUser ← Base64 مع مسح النص الصريح من الذاكرة ورسائل أخطاء عربية.
- `DatabaseConfigurationStore`: حفظ/قراءة XML في AppContext.DataFolder، وكلمة المرور على القرص مشفرة دائمًا.
- `SchemaMigration` + `SchemaMigrationPlanner`: منطق تخطيط الترحيلات المرتّبة المتكرر آمنًا (Idempotent) مع رفض الإصدارات المكررة وفجوات الترتيب وقاعدة أحدث من التطبيق — تغذي مدير الترحيلات في M3.
- المراجع: HR.DAL + System.Security/System.Xml؛ HR.Tests + مرجع مشروع HR.DAL.
- اختبارات QA جديدة DB01–DB13 (13 اختبارًا): حقن TOP/LIMIT، DISTINCT، المعرّف التلقائي، now، TRUE/FALSE، إخفاء كلمة المرور في ToString، التحقق العربي، دورة DPAPI ورفض القيمة التالفة، دورة المخزن مع التأكد من عدم وجود النص الصريح في الملف، ترتيب/تكرار/فجوة/أكثر-جدة للترحيلات، اقتباس المعرّفات، سلسلة Jet. اجمالي الأختبارات: 43 (Run 46276891037: Passed 43, Failed 0).

### Multi-Database Workstream — المرحلة M4: شاشرتا الإعداد وبوابة أول تشغيل (منفَّذة)

- `HR.BLL/DatabaseSetupBLL`: منسّق مسار الإعداد بالكامل — التحقق، اختبار الاتصال، إنشاء قاعدة البيانات، التهيئة، الحفظ (المحرك الثلاث)، وBootstrap لـ PostgreSQL (إنشاء عند العدم ← تهيئة عند الفراغ ← SchemaVersion ← ترحيلات معلّقة). دفق الإعدادات لشاشة الإعدادات محمي بـ Database.Manage/Settings.Manage ويُسجل في سجل العمليات؛ دفق أول تشغيل بلا جلسة وبلا تحقق صلاحية. كلمة المرور: لا تُعاد إلى الواجهة أبدًا، والحفظ بكلمة فارغة يعيد استخدام شفرة DPAPI المخزّنة (مع نفس المحرك)، وBootstrap بعد إعادة التشغيل يقرأ الإعداد المحفوظ مباشرة بدون دورة عبر النموذج.
- `HR.Entities/DatabaseSetupModel`: نموذج UI بلا اعتماد على HR.DAL (كلمة المرور الصريحة في الذاكرة أثناء التحرير فقط).
- `HR.UI/UI/DatabaseSetupPanel`: لوحة حقول مشتركة للشاشرتين — محدد المحرك (ثلاثة أنواع)، حقول Access (مسار MDB + استعراض + إنشاء ملف جديد)، حقول PG (Host/Port/قاعدة/مستخدم/كلمة مرور مخفية/SSL بالقيم الستّ المسموحة/مهلة).
- `FrmDatabaseSetup` (بوابة أول تشغيل): تظهر من Program.Main قبل شاشة الدخول عند عدم وجود إعداد صالح؛ أزرار اختبار الاتصال/إنشاء/تهيئة/حفظ مع مؤشر حالة ملوّن، والحفظ يستبقه تحقق ثم اختبار اتصال ناجح، والإلغاء يُخرج من البرنامج (لا دخول بلا إعداد). المسار يُمهّد من AppContext.DatabasePath.
- `FrmDatabaseSettings` (للمسؤول): تحمّل الإعداد المحفوظ (كلمة المرور فارغة = بلا تغيير)، تحذير ثابت أن تغيير المحرك لا ينقل البيانات ولا يحذف القاعدة القديمة، تأكيد قبل الحفظ، والتفعيل عند إعادة التشغيل. أُضيفت إلى قائمة "إدارة قاعدة البيانات" في FrmMain مع حاجز صلاحية.
- ربط المدير في Program.Main: لا إعداح ← شاشة الإعداد؛ Access ← مسار التهيئة القائم بلا تغيير؛ PostgreSQL ← Bootstrap من الإعداد المحفوظ ثم رسالة معلوماتية صاريحة أن مسار بيانات الشاشات على PG ينعّط بعد هجرة توقيعات DAL (M2-signature).
- اختبارات جديدة DB21–DB25 (5): خريطة التحقق العربية، دورة حفظ/تحميل بلا نص مصريح على القرص وبلا إكشاف للكلمة للواجهة، إعادة استخدام الشفرة عند كلمة فارغة، حجر دفق الإعدادات بلا جلسة وقبوله لمسؤول، فشل العمليات على نماذج غير صالحة برسائل عربية.

### Multi-Database Workstream — المرحلة M2-توقيعات: مسح الـ OleDb من BLL/UI والمستودعات (منفَّذة)

- مهاجرة التوقيعات: جميع ملفات المستودعات الـ 24 (HR.DAL) وDemoDataBLL (HR.BLL) انتقلت من OleDbConnection/OleDbCommand/OleDbDataReader/OleDbParameter/OleDbTransaction/OleDbException إلى أنواع ADO.NET الأساسية DbConnection/DbCommand/DbDataReader/DbParameter/DbTransaction/DbDataAdapter/DbException — بلا أي تغيير سلوكي: نفس الأوامر SQL، نفس المعاملات الموضعية، نفس المعاملات (الترانزاكشن).
- مركزة الإنشاء: `Db.CreateCommand(sql, connection[, transaction])` عبر `connection.CreateCommand()` — لا `new OleDbCommand` خارج Db.cs؛ والإطلاق على معاملة أجنبية عن Jet يُرفض برسالة واضحة (مزوّد Jet لا يقبل إلا معاملات خاصّة باتصاله).
- مساعد `Db.Add(command, parameter)`: لأن `DbParameterCollection.Add` يعيد موقع int (خلاف `OleDbParameterCollection.Add` القديم الذي كان يعيد المعامله) — جميع مواقع الإسناد بالقيمة (11) حولت، وأُعيد إثبات إسناد dayParameter/shiftParameter في ScheduleDAL بعد أن أسقطته المعالجة الآلية.
- نقل التحقق من ملف النسخة الاحتياطية من BLL إلى DAL: `Db.VerifyJetFileOpens(path)` فتح MDB أي وقراءة فهرسه (بديل اكتشاف GetOleDbSchemaTable الذي كان في BackupBLL).
- OleDb الآن حصريّ بالملفات الخمسة الخاصة بـ Access: Db، DbInitializer، DbSchema، AccessDatabaseProvider، AccessDialect — وصفر OleDb في BLL/UI/Services/Helpers وفي المستودعات الـ 24.
- اختبارات جديدة DB26–DB28 (3): DB26 مسح انعكاسي لكامل سطح HR.BLL (الأنواع العودية، المعاملات، الخواص، الحقول) يثبت صفر أنواع System.Data.OleDb؛ DB27 مصانع Db.P/PDate/PCurrency/PNullableId تعيد DbParameter بالقيم واللافوء صحية؛ DB28 ارتباط مصفوفة معاملات أساسية ورفض معاملة غريبة عن Jet.
- حد شفاف منلقول: هجرة التوقيعات لا تعني ترجمة لهجة SQL — المستودعات ما زالت تحوي [أقواس] وIIf وNow() و? وTOP و@@IDENTITY؛ شاشات PG الفعلية تتطلّب مرحلة ترجمة اللهجة لكل مستودع (مرحلة قادمة).
- CI الأخير: بناء ناجح واختبارات 58/58 (الـ 55 سابقة + DB26–DB28) بعد 5 إصلاحات تجميع/اختبار مركّزة (Run 46290944628: Passed 58, Failed 0).

### Multi-Database Workstream — المرحلة M8: ترجمة لهجة SQL تلقائيًا عند التشغيل (منفَّذة)

- `PostgreSqlSqlTranslator` (جديد في HR.DAL): المستودعات تواصل كتابة لهجة Access كما هي، والمترجم يحوّل كل بند Access إلى PostgreSQL خارج النصوص الحرفية: علامات `?` الموضعية ← `@p0..@pN` بالترتيب، `[Ident]` → `"Ident"`، `Now()` → `now()`، `@@IDENTITY` → `LASTVAL()`، الـ `SELECT [DISTINCT] TOP n` المتمّة → `LIMIT n` اختيامية، `True/False` → `TRUE/FALSE` — ويفشل فشلًا صاريخًا برسالة عربية عند بقاء أي بند غير قابل للترجمة (مثال IIf) — لا يوجد SQL خاص بـ Access يصل إلى PostgreSQL صمتًا.
- توجيه الواجهة: `Db.Activate(configuration)` — Access (أو لا إعداد) → مسار Jet القائم بلا أي تغيير؛ PostgreSQL → الاتصال عبر المزوّد، والترجمة في `CreateCommand`/`SetCommandText`، وإعادة إسكناء قيم المعاملات على معاملات أصلية مسمّاة `@pN` بترتيب الإضافة (المعامل المرفق هو المُعاد — تعديلات `.Value` داخل الحلقات تصل إلى الأمر). فحص ملكية المعاملة في CreateCommand ثلاثي الوسائط أصبح محايدًا للمحرك.
- تهجير ميكانيكي كامل: 213 موقع `Parameters.Add` مباشرًا ← `Db.Add`، 13 إسناد `CommandText` بعد الإنشاء (بما في الإعادات المشروطة داخل الحلقات واختيارات الهوية) ← `Db.SetCommandText`، AddRange في DemoDataBLL ← `Db.BindParameters`، وتفريغ المعاملات قبل إعادة توجيه الأمر نحو الهوية (مزوّد Npgsql يرفض المعاملات غير المستخدمة).
- التشغيل في Program.Main: بعد بوابة أول تشغيل — `DatabaseSetupBLL.ActivateSavedEngine()` ثم Bootstrap لكل محرك، والشاشات تكمل إلى تسجيل الدخل على PostgreSQL عبر طبقة الترجمة (رسالة الحظر المؤقتة أُزيلت).
- اختبارات جديدة DB29–DB35 (7): الترقيم، حصانة النصوص الحرفية والأقواس المفارطة، الأقواس/الهوية/Now، TOP→LIMIT مع DISTINCT والفاصلة المنقوطة، True/False، الفشل الصاريخ، وخريطة تفعيل المحرك وإلغاؤه. اجمالي الأختبارات: 65 (الـ 58 سابقة + 7) — Run 46292735981: Passed 65, Failed 0.
- حد شفاف: الترجمة مختبرة منطقيًا في CI فقط — التشغيل الفعلي ضد سيرفر PostgreSQL حقيي (اختبارات الـ 13 سيناريو، مقارنة نتائج المحركين) لم يحدث بعد؛ كذلك مقارنة السلوسلوكية الفرعية: مقارنة النصوص في PostgreSQL حساسة للحالة (Username) بينما Access غير حساسة — موثقة كافرق معروف.

### Multi-Database Workstream — المرحلة M5: النسخ الاحتياطي لـ PostgreSQL وأداة نقل البيانات (منفَّذة)

- `PostgreSqlBackupRunner` (جديد في HR.BLL): تنفيذ النسخ/الاستعادة عبر أدوات السيرفر الرسمية pg_dump/pg_restore. تحديد موقع الأداة في وقت التشغيل: إعداد `Backup.PgToolsFolder` (قاعدة 36 — قابل للضبط وليس مركّزًا) ثم مجلدات PATH ثم مجلدات PostgreSQL القياسية مرتّبة نزوليًا بالإصدار، وفشل وجودها رسالة عربية توضّح أنه متطلب توزيع. بناؤا الوسائط طريقات نقية قابلة للاختبار (BuildDumpArguments/BuildRestoreArguments) ولا تحمل كلمة المرور أبدًا — تُمرّ فقط عبر متغير البيئة PGPASSWORD للعملية الابناء (لا تظهر في قائمة العمليات ولا في السجلات). كل نسخة يُتحقق من سلامتها بـ `pg_restore --list` (خروج 0 وقائمة غير فارغة — بلا حاجة لاتصال بالسيرفر) وحجم > 0؛ الاستعادة بـ `--clean --if-exists` بعد نسخة أمان PreRestore من القاعدة الحالية.
- توجيه المحرك في BackupBLL: التفريع على `Db.IsPostgreSqlActive` — مسار Access بلا أي تغيير؛ مسار PostgreSQL ينتج أرشيف بتنسيق custom بامتداد `.dump` مع صفّ BackupLogs (عبر واجهة Db المترجمة) والتدقيق والسجل كما هما. حذف النسخ المنتهية وقائمة الملفات تعرفان `.dump`، و`DatabaseSizeBytes` قياس `pg_database_size` على PostgreSQL، و`CompactDatabase` يرفض على PostgreSQL بتوجيه إلى VACUUM (ضغط Jet لا معنى له على السيرفر).
- `AccessTransferSource` (جديد في HR.DAL — الملف السادس المحصور بـ OleDb): قراءة أي ملف MDB اختياريًا كـ DataTable مع فحص وجود الجدول عبر GetOleDbSchemaTable — OleDb لا يتجاوز حدود الكلاس (اختبار DB26 الانعكاسي يبقى أخضر).
- `DataTransferBLL` (جديد في HR.BLL) + شاشة `FrmDataTransfer` (ادراج في قائمة إدارة قاعدة البيانات بصلاحية Database.Manage/Settings.Manage): نقل 42 جدولًا بترتيب اعتمادات المفاتيح الأجنبية (كل والد قبل ابنه؛ SchemaVersion داخلية لـ PostgreSQL لا تُنقل أبدًا). عقود السلامة: نسخة أمان PreTransfer موثّقة من المصدر إلزامية قبل البدء، رفض مبدئي + إعادة فحص داخل كل معاملة لأي جدول هدف غير فارغ (لا تدمير صامت ولا مزج بيانات)، معاملة لكل جدول بمعاملات أصلية معادلة للمحرك، تحقق مدّ قراءة = إدراج وإلا تراجع وإيقاف، ومزامنة ترقيم الهوية بـ `setval(pg_get_serial_sequence(...))` لكل جدول ممتلئ، وتقرير عربي مجمّع لكل جدول.
- إصلاح انحدار كامن في مترجم M8 (اكتشف أثناء تخطيط M5): المخطط المولّد لـ PostgreSQL يعرّف المعرفات دون اقتباس فتنطويها السيرفر إلى lowercase — الترجمة `[Ident] → "Ident"` بحافظة الحالة كانت ستفشل على سيرفر حقيي؛ أصبحت تطوّي المعرف المقتبس إلى lowercase (المعرفات في Access غير حساسة للحالة فالدلالك المختلف محافظ على المعنى) — اختبار DB36.
- اختبارات جديدة DB36–DB40 (5): طيّ المعرفات المقتبسة، وسائط pg_dump/pg_restore الكاملة الخالية من كلمة المرور، صحة خريطة ترتيب النقل (لا تكرار، تراتب FK، خريطة مزامنة الهوية)، وتجميع التقرير. اجمالي الأختبارات: 70 (65 سابقة + 5) — Run 46294850068: Passed 70, Failed 0.
- حد شفاف: منطق الأدوات والنقل مختبر كمنطق صافٍ في CI فقط — التشغيل الفعلي لـ pg_dump/pg_restore وجولة نقل كاملة ضد سيرفر حقيي من المراحل التالية (M7، سيناريو 12–13)؛ ووجود أدوات PostgreSQL على الجهاز متطلب توزيع موثّق في M6 (الأدلة والمثّبّت).

### Multi-Database Workstream — المرحلة M6: حزمة التوزيع + حزم Npgsql + الأدلة الثلاثة (منفَّذة)

- `.github/workflows/build.yml`:
  - خطوة جديدة «Bundle Npgsql 4.1.x»: تنزيل Npgsql 4.1.14 مع اعتمادياتها مثبّتة الإصدارات (System.Threading.Channels 4.7.1، System.Memory 4.5.5، System.Runtime.CompilerServices.Unsafe 4.7.1، System.Buffers 4.5.1، System.Numerics.Vectors 4.5.0، System.Text.Encoding.CodePages 4.7.1) ثم نسخ أفضل تجميع لكل حزمة من `lib\net461` (باحتياط net46/net451/netstandard2.0) **إلى جذر مجلد الإخراج بجانب ModernTime.exe** — لأن `PostgreSqlDatabaseProvider` يحمّل Npgsql زمن التشغيل بالانعكاس من مجلد التطبيق (`Assembly.Load("Npgsql")`)؛ غياب Npgsql.dll بعد التجميع يُخرق الخطوة (exit 1). لا مرجع ترجمة يُضاف إلى أي مشروع — بقاء قاعدة «لا OleDb/Npgsql في البناء» كما هي.
  - خطوة Collect تنسخ الآن أيضًا `Database\PostgreSQL_Schema.sql` إلى `output\Database\` — كان غائبًا عن الحزمة وكان سيجعل تهيئة PG تفشل على الأجهزة المنشورة (`PostgreSqlDatabaseProvider.ResolveSchemaPath` يبحث في `مجلد التطبيق\Database\`).
  - خطوة «Build installer (Inno Setup)»: `choco install innosetup` ثم تجميع `Installer\ModernTimeSetup.iss` عبر ISCC إلى `dist\MGO.HR-Setup.exe`؛ فشل choco أو فشل تجميع المُثبِّت مُخرِق، وغياب ملف ISCC بعد التثبيت تحذير غير مُخرِق. أرتيفكت منفصل `MGO.HR-Setup`، وخطوة Release (الوسوم فقط) ترفق `ModernTime.zip` + `MGO.HR-Setup.exe` عند وجوده.
- `Installer/ModernTimeSetup.iss` (جديد): تثبيت كل محتويات الإخراج في `{autopf}\MGO.HR`؛ فحص .NET Framework 4.8 (مفتاح `Release ≥ 528040`) برسالة عربية وفتح صفحة التحميل الرسمية — بلا تثبيت صامت؛ مهمة اختيارية غير محددة افتراضيًا لفتح صفحة تنزيل PostgreSQL بموافقة صريحة فقط؛ اختصارات قائمة ابدأ/سطح المكتب؛ **لا يثبّت المُثبِّت PostgreSQL ولا يعدّل خدمات Windows إطلاقًا**؛ إلغاء التثبيت يحذف ملفات البرنامج فقط ويحفظ ملفات البيانات المنشأة زمن التشغيل (قاعدة MDB والنسخ الاحتياطية والسجلات داخل مجلد البرنامج).
- الأدلة الثلاثة (عربية، مرتبطة بالكود الفعلي):
  - `Docs/INSTALL_POSTGRESQL_SERVER.md`: الإصدار 14+، إنشاء حساب تطبيق غير مالك (ليس superuser)، `pg_hba.conf`، أدوات pg وموقعها (الإعداد `Backup.PgToolsFolder`)، قائمة تحقق وما بعد التثبيت.
  - `Docs/SETUP_POSTGRESQL_NETWORK.md`: `listen_addresses`، قواعد `pg_hba.conf` لنطاق العملاء فقط، جدار النار على 5432، SSL (`Prefer` افتراضيًا و`VerifyCA`/`VerifyFull` للتحقق الكامل)، التزامن، العميل بلا Server/pgAdmin.
  - `Docs/CLIENT_MACHINES_GUIDE.md`: جدول متطلبات الأوضاع الثلاثة، تدفق شاشة الإعداد الأولى (اختبار/إنشاء/تهيئة/حفظ)، النسخ الاحتياطي لكل محرك، جدول مشكلات مطابق لفئات `ConnectionFailureClassifier`.
- `Tools/RealMachineVerification.ps1` (توسيع تزايدي — الأقسام السابقة وأكواد الخروج 0/1/2 كما هي): قسم جديد `[2b] PostgreSQL`: تحديد pg_dump/pg_restore بنفس ترتيب بحث `PostgreSqlBackupRunner.LocateTool` (`Backup.PgToolsFolder` عبر `-PgToolsFolder` ← PATH ← `Program Files\PostgreSQL\<الإصدار>\bin` الأحدث أولًا)، اختياري `-PgDumpFile` للتحقق من أرشيف نسخة عبر `pg_restore --list`، فحص TCP اختياري (`-PgHost`/`-PgPort`) بلا تخزين أو إدخال بيانات اعتماد في السكربت، وقائمة تحقق للأوضاع الثلاثة تشير إلى `Docs/TEST_SCENARIOS.md`؛ غياب الأدوات تحذير افتراضيًا وفشل مسجَّل فقط مع `-RequirePg` (أجهزة Access الصرفة تظل تعبر).
- دليل CI: تشغيل 46296465858 أخضر بالكامل (1m17s) — 70/70 اختبارات + تجميع Npgsql مؤكّد في السجل (Npgsql.dll و10 تجميعات اعتماد) + تجميع ISCC فعلي: MGO.HR-Setup.exe بحجم 3,241,276 بايت وأرتيفكت MGO.HR-Setup منشور.
- حد شفاف: التحقق من التجميع والحزمة يحدث في CI (windows-latest: YAML + تجميع ISCC فعلي + Npgsql.dll مؤكَّد في الإخراج)؛ **التثبيت الفعلي من الحزمة والتشغيل على جهاز فعلي من M7** (السيناريوهات 1–3 من الثلاثة عشر). لا اختبارات C# جديدة — لا منطق منتج جديد؛ كل ما أُضيف عبوة وتوزيع وتوثيق.

- إصلاح خلل حرج أبلغ عنه مستخدم في إصدار v2.1.0 (First-Run Gate): DatabaseSetupPanel كان يربط قائمة المحرك عبر DataSource/BindingSource داخل المُنشئ قبل انضمامه إلى النافذة أماميًا، ولا يوجد BindingContext في هذه اللحظة فتبقى القائمة فارغة، والتعيين `SelectedIndex = 0` يرمي ArgumentOutOfRangeException وينهار أول تشغيل كاملًا (Program.Main bootstrap failed — تقرير مستخدم على جهاز فعلي). الإصلاح بالسبب الجذري: تعبئة Items مباشرًا — فهرس الكومبو = EngineCode (0/1/2) لأن ReadModel يقرأ SelectedIndex وليس SelectedValue، فربط BindingSource كان زائدًا وخطرًا خارج سياق الربط — مع إزالة مرجع System.Collections.Generic الغير مستعمل.

- إصلاح خلل حرج ثانٍ أبلغ عنه المستخدم على جهاز فعلي (إصلاح 13 — خطورة P0: يكسر الإقلاع الثاني على Access): عند اختيار Access والضغط على «حفظ الإعدادات والمتابعة» انهار التهيئة بـ `OleDbException: Table 'FingerprintLogs' already has an index named 'IX_LogTime'` من `DbInitializer.EnsureIndex` (سطر 468) عبر `ApplySchemaUpgrades` ← `EnsureInitialized` ← `Program.Main`. الجذر المُثبَت: قيود `GetOleDbSchemaTable(OleDbSchemaGuid.Indexes)` مرت بطول (TABLE_CATALOG, TABLE_SCHEMA, INDEX_NAME, TYPE, TABLE_NAME) — كان الكود يمرر اسم الجدول في موضع INDEX_NAME (الوسيط الثالث) فيستعلم عن فهرس اسمه اسم الجدول، فلا يجد شيئًا ويظن فهرسًا موجودًا مفقودًا ويصدر CREATE INDEX ثانيًا فينهار؛ الخطأ يظهر في الإقلاع الثاني فقط (الإقلاع الأول ينشئ الفهارس) ولذلك لم تلتقطه اختبارات CI — HR.Tests لا يفتح MDB حقيقيًا (Jet على Windows فقط). نفس عيب الترتيب كان في `DbSchema.GetIndexes` (مصفوفة 4 عناصر تضع اسم الجدول في موضع TYPE). الإصلاح في الموضعين: اسم الجدول في الخانة الخامسة `{ null, null, null, null, tableName }` مع فلترة عميل إضافية على `TABLE_NAME` وتخطي قيم DBNull — بيانات المستخدم لم تُمس إطلاقًا (المسار كان استعلامًا خاطئًا ثم CREATE INDEX مرفوضًا؛ لا حذف ولا كتابة بيانات)، والإقلاع التالي سيتخطى الفهارس الموجودة ويكمل الترقية.

### بنود لم تُنفَّذ بعد (بشفافية)
- اختبارات التكامل مع Jet/WinForms/ZKTeco وسيناريوهات ScheduleBLL 13–15 وقياسات الأداء على جهاز فعلي — أداة القياس جاهزة في `Tools/RealMachineVerification.ps1`؛ قرار الوسم/النشر للإصدار 2.0 (مالك المستودع — CI ينشئ Release تلقائيًا عند الوسم).
