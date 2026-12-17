# توثيق محرك النسخ الاحتياطي والتثبيت — المرحلة الحادية عشرة (بند 11-أ)

> النموذج المعتمد §7 من المخطط المؤسسي: وثيقة مكتوبة من قراءة فعلية للكود المصدري لطبقة
> المحرك والمثبِّت خلف شاشات النسخ/الإعداد، وليست من أسماء النوافذ. المصدر: فرع الكود
> `vibe/moderntime2-phase1-audit-5a98c5` (آخر كومِيت `7cfc11b`) — 7 ملفات بمجموع 1608 سطرًا
> (BackupBLL 504، PostgreSqlBackupRunner 376، BackupDAL 70، BackupLog 31، DatabaseSetupBLL 352،
> Program.cs 165، ModernTimeSetup.iss 110)؛ كل الأرقام والأدلة أدناه من الكود الحرفي.
> شاشات UI الخاصة بهذه الوحدة وُثّقت سلفًا ضمن SYSTEM.md (المرحلة 8): §9 FrmBackupRestore،
> §15 عائلة FrmDatabaseSetup+FrmDatabaseSettings، §3 FrmSplash، و§14 FrmDataTransfer (نقل
> البيانات موضوع مستقل) — خارج نطاق هذه الوثيقة وفق قاعدة FrmLogin في §1-ط؛ هذه الوثيقة تغطي
> طبقة المحرك والمثبِّت خلف تلك الشاشات، مع مرجع متبادل لكل قسم.
> لا قرار صلاحيات معلَّق في هذه الوحدة: بوابات النسخ/الاستعادة/الحفظ/الإعداد كلها خلف
> صلاحيات BLL مع تدقيق، والإخفاء في الشاشات عرض فقط (rule 11).
> لا فجوة وظيفية موثقة اكتُشفت أثناء التوثيق.

---

## 1. محرك النسخ الاحتياطي والاستعادة (BackupBLL + PostgreSqlBackupRunner + BackupDAL + BackupLog)

المرجع المتبادل: الشاشة = SYSTEM.md §9 (FrmBackupRestore). النطاق: 981 سطرًا في 4 ملفات.

| # | العنصر | الوصف كما هو مبني |
|---|---|---|
| 1 | المصادر | HR.BLL/Backup/BackupBLL.cs (504) + HR.BLL/Backup/PostgreSqlBackupRunner.cs (376) + HR.DAL/BackupDAL.cs (70) + HR.Entities/BackupLog.cs (31)؛ docstring BackupBLL يعلن القاعدة: «rule 23 — نسخ MDB بطوابع زمنية مسجلة في BackupLogs مع تدقيق، والاستعادة تأخذ نسخة أمان PreRestore أولًا» |
| 2 | أنواع النسخ الأربعة | TypeManual / TypeAuto / TypePreRestore / TypePreCleanup ثوابت معلنة (BackupBLL.cs:24-27) + FilePrefix «ModernTime_» (:28) — تظهر في السجل وفي أسماء الملفات وفي الاحتفاظ |
| 3 | مجلد النسخ | DefaultBackupFolder (:34-46): مفتاح «Backup.Folder» من الإعدادات يعلو (rule 36 — لا قيم مضمّنة)، وإلا DataFolder\Backups؛ المجلد يُنشأ عند الطلب |
| 4 | بوابات الصلاحيات | Backup(targetFolder, backupType): RequirePermission(«Backup.Execute») لكل الأنواع عدا Auto (:50-56)؛ BackupForMaintenance بلا بوابة — المنادي (أدوات التنظيف المميزة) يفرض صلاحيته الخاصة Settings.Manage (:63-67)؛ GetLog خلف RequireAnyPermission {Backup.Execute\|Backup.Restore} (:362-365) |
| 5 | توجيه المحرك | BackupInternal يوجّه بـ Db.IsPostgreSqlActive → BackupPostgreSql : BackupAccess (:70-77)؛ docstring BackupPostgreSql: المستودعات وصف BackupLogs (عبر واجهة Db المترجمة) والتدقيق behave كما على Access حرفيًا — يختلف آلية الأرشيف فقط |
| 6 | نسخة Access | BackupAccess (:83-137): File.Copy من مسار القاعدة الحي إلى ModernTime_yyyyMMdd_HHmmss.mdb ثم تحقق إلزامي قبل الوثوق |
| 7 | التحقق B-01 (Access) | VerifyBackupFile (:219-263): حجم ≥ 4096 بايت + قراءة ترويسة 20 بايت + توقيع «Standard Jet DB» عند الإزاحة 4 + Db.VerifyJetFileOpens (فتح كتالوج المخطط فعليًا)؛ النسخة التالفة تُسجَّل Status=Failed + AuditBLL «Backup.VerifyFailed» + BusinessException صريحة للمُنادي (:140-150) — ولا تُحتسب في LastBackupTime لأن الاستعلام يشترط Status='Completed' (BackupDAL.cs:21-26) فيُعاد النسخ التلقائي |
| 8 | نسخة PostgreSQL | BackupPostgreSql (:139-166): pg_dump بصيغة مخصصة (.dump — BuildDumpArguments «--format=custom» :113-134) ثم VerifyDumpFile |
| 9 | تحقق الأرشيف (PG) | VerifyDumpFile (:174-213): الملف موجود وغير تافه + «pg_restore --list» يخرج 0 بقائمة محتوى غير فارغة، وإلا رفض عربي «ليس أرشيف pg_dump صالحًا» |
| 10 | الاستعادة (Access) | Restore (:269-297): بوابة RequireAnyPermission {Backup.Restore\|Backup.Execute}؛ منع الاستعادة فوق ملف القاعدة الحالي نفسه؛ رفض النسخة غير الصالحة برسالة عربية صريحة «بياناتك الحالية لم تُلمس»؛ نسخة أمان PreRestore تُؤخذ أولًا ثم الاستبدال؛ صف BackupLog نوع Restore بحالة Restored مع RestorePath + تدقيق «Backup.Restore» |
| 11 | الاستعادة (PG) | RestorePostgreSql (:302-336): VerifyDumpFile أولًا ثم نسخة أمان PreRestore من القاعدة الحالية ثم pg_restore «--clean --if-exists» إلى القاعدة المضبوطة (BuildRestoreArguments :136-158)؛ صف Restore يُسجل بمسار منطقي «PostgreSQL/host/db» |
| 12 | عقد الصيانة الأحادية | docstrings Restore/RestorePostgreSql: إغلاق بقية الأجهزة إلزامي أثناء الاستعادة — إجراء صيانة أحادي المستخدم (الرسائل العربية تذكّر بذلك) |
| 13 | الاحتفاظ | PurgeExpiredBackups (:180-218): Backup.RetentionDays (افتراضي 30؛ ≤0 يبقي الكل) بحذف ModernTime_*.mdb و*.dump الأقدم من الحد؛ تعليق الكود: «الإعداد كان موجودًا ولم يُنفذ قط — إصلاح جذري»؛ إخفاقات الحذف تُسجَّل ولا تفسد نتيجة النسخ؛ الحذف الفعلي يُدقَّق «Backup.Purge» مع عدد النازِح وRetentionDays والمجلد |
| 14 | النسخ التلقائي | RunAutoBackupIfDue (:379-409): Backup.AutoEnabled (افتراضي true) + Backup.AutoTime (افتراضي «23:30») + مرة واحدة يوميًا عبر LastBackupTime(TypeAuto) — آخر Auto مكتمل يجب أن يكون من يوم سابق؛ أي إخفاق يُسجَّل فقط ولا يمنع العمل؛ يستدعيه مؤقّت FrmMain كل 60 ثانية (FrmMain.cs:64-70 — Tick يستدعي أيضًا RunAutoDownloadIfDue وRefreshAlertsCounter)؛ شريط حالة FrmMain يعرض «آخر نسخة» بلون حسب الحالة (FrmMain.cs:594-613) |
| 15 | حجم القاعدة | DatabaseSizeBytes (:412-434): موجَّه بالمحرك — حجم ملف MDB على Access، وpg_database_size(current_database()) على PostgreSQL عبر BackupDAL.PostgreSqlDatabaseSizeBytes؛ تعليق الكود: «SQL الخاص بالمحرك يعيش في DAL — لا في BLL» (بند BL2b)؛ 0 عند تعذّر التحديد |
| 16 | الضغط (Access حصرًا) | CompactDatabase (:437-504): JRO late-bound COM بلا مرجع تجميع جديد (Type.GetTypeFromProgID(«JRO.JetEngine») — والإتاحة غيابها BusinessException عربية)؛ ضغط إلى .compact.tmp مع نسخة أمان .before-compact.bak ثم تبديل مع تراجع عند فشل النقل؛ رفض صريح على PostgreSQL بتوجيه إلى VACUUM (pgAdmin/psql)؛ Db.ResetConnectionString بعد النجاح |
| 17 | كلمة مرور PGR — النقل الآمن | PostgreSqlBackupRunner (:12-21 docstring + :250-261): كلمة المرور (بعد Unprotect من DPAPI عند الاستدعاء :168/:219) تنتقل حصرًا عبر متغير البيئة PGPASSWORD لعملية الابن — لا في وسائط العملية (ظاهرة في مدير المهام) ولا في السجلات؛ UseShellExecute=false + CreateNoWindow=true |
| 18 | تحديد أدوات pg | LocateTool (:24-75): «Backup.PgToolsFolder» (rule 36) ثم PATH ثم مجلدات تثبيت PostgreSQL المعيارية (ProgramFiles*\PostgreSQL\<إصدار>\bin تنازليًا بالإصدار)؛ فشل قراءة الإعدادات يُسجل ويستمر البحث — LocateTool يعمل حتى بلا مخزن إعدادات (أول تشغيل/CI/قبل الإقلاع)؛ الغياب الكامل يتحول BusinessException عربية لدى المنادي |
| 19 | سجل BackupLogs | كيان BackupLog بثمانية حقول: BackupId/BackupType/FilePath/FileSize/CreatedAt/CreatedBy/Status/RestorePath (BackupLog.cs:8-31)؛ BackupDAL يوفر Insert/MarkRestored/LastBackupTime/PostgreSqlDatabaseSizeBytes/Search(maxRows) كلها عبر واجهة Db المترجمة — سلوك مطابق بين المحركين |

---

## 2. محرك الإعداد والتشغيل الأول (DatabaseSetupBLL + بوابة Program.Main)

المرجع المتبادل: الشاشات = SYSTEM.md §15 (عائلة FrmDatabaseSetup/FrmDatabaseSettings). النطاق: 517 سطرًا في ملفين.

| # | العنصر | الوصف كما هو مبني |
|---|---|---|
| 1 | المصادر | HR.BLL/Common/DatabaseSetupBLL.cs (352) + HR.UI/Program.cs (165)؛ docstring DatabaseSetupBLL: «ينسّق مسار إعداد قاعدة البيانات (بوابة أول التشغيل وشاشة الإعدادات)؛ UI يمرر DatabaseSetupModel ويستقبل SetupResult ولا يلمس HR.DAL مباشرة؛ كلمة المرور تخرج من النموذج كمشفَّر DPAPI فقط» |
| 2 | بوابة التشغيل الأول | Program.Main (:33-66): إن لم يوجد HasSavedConfiguration يُعرض FrmDatabaseSetup عرضيًا (ShowDialog) والإلغاء يخرج من التطبيق؛ ثم LoadSavedConfiguration + ActivateSavedEngine (توجيه واجهة Db للمحرك المحفوظ — Access يبقى على المسار القديم وPostgreSQL يفعّل الترجمة الزمنية لـSQL) |
| 3 | Bootstrap بعد الإقلاع | EngineCode != 0 → BootstrapSavedPostgreSql: يعيد استخدام مشفّر DPAPI المحفوظ كما هو (لأن رحلة النموذج تفقد كلمة المرور — LoadSavedConfiguration لا يكشفها قط)؛ وإلا BootstrapBLL.EnsureDatabase (Access)؛ الفشل: تسجيل خطأ + Theme.ShowError عربية + خروج آمن؛ ثم UserBLL.InitializeFirstAdmin + SettingsBLL.Refresh |
| 4 | كلمة المرور DPAPI | كلمة المرور مشفرة DPAPI فقط ولا تُكشف للواجهة أبدًا — LoadSavedConfiguration يفرغ الحقل دائمًا (DatabaseSetupBLL.cs:25-49) |
| 5 | العمليات | Validate (قائمة مشاكل عربية فارغة = صحيح) / TestConnection (فتح اتصال وإغلاقه) / CreateDatabase (يرفض قاعدة موجودة مسبقًا برسالة صريحة — لا شيء يُنشأ) / Initialize (يتطلب وجود القاعدة، يهيئ المخطط والبذور + EnsureSchemaVersionTable) (:56-107) |
| 6 | VerifyInstallation (بند 5.2) | (:108-145) فحص سلامة التثبيت لمعالج أول تشغيل — قراءة فقط عدا EnsureSchemaVersionTable idempotent داخل GetAppliedVersions: وجود القاعدة + IsInitialized (اكتمال CoreTables الجوهرية) + قابلية قراءة سجل إصدارات المخطط SchemaVersion مع عدّ الإصدارات المسجلة في الرسالة |
| 7 | الحفظ — بوابتان متميزتان | SaveConfiguration: بوابة أول تشغيل بلا جلسة وبلا فحص صلاحية (:171-174)؛ SaveConfigurationForSettings/TestConnectionForSettings: من شاشة الإعدادات خلف RequireAnyPermission {Database.Manage\|Settings.Manage} + تدقيق بسياق AuditContext «Database.EngineSetup» (:176-181) |

---

## 3. المثبِّت ModernTimeSetup.iss (v2.0.0)

النطاق: ملف واحد 110 سطرًا. لا شاشات — هذا هو جهاز النشر نفسه.

| # | العنصر | الوصف كما هو مبني |
|---|---|---|
| 1 | البنية والتجميع | سكربت Inno Setup 6 يُجمَّع في CI (GitHub Actions — ISCC.exe وفق ترويسة الملف :1-2)؛ مصادر الحزمة من خطوة «Collect output» في الـworkflow: ModernTime.exe + Database\ModernTime_Schema.sql + Database\PostgreSQL_Schema.sql + تجميعات Npgsql 4.1.x المرفقة (:3-7) |
| 2 | قرار نشر: PostgreSQL لا يُثبَّت | الترويسة (:8-12) + تعليق [Dirs]: PostgreSQL Server لا يثبته الحزمة أبدًا — وضع Access لا يحتاج محرك قواعد إطلاقًا، وعميل شبكة PostgreSQL يحتاج تجميعات Npgsql المرفقة فقط؛ المهمة الاختيارية «openpgdownload» تفتح صفحة تنزيل PostgreSQL الرسمية بعد موافقة المستخدم الصريحة (Tasks :43-46 + CurStepChanged :105-110) |
| 3 | فحص .NET 4.8 | NetFx48MinRelease = 528040 (:82)؛ PrepareToInstall يقرأ Registry Release (HKLM NDP\v4\Full) وإن كان أقل يمنع التثبيت برسالة عربية (CustomMessages :36-38) ويفتح صفحة التنزيل الرسمية بدل تثبيت صامت (:85-100) |
| 4 | فصل البرنامج عن البيانات | DefaultDirName={autopf}\MGO.HR للملفات البرمجية فقط (التنفيذي والمكتبات وSQL المخطط)؛ بيانات التشغيل (MDB/الإعدادات/السجلات/النسخ) في {commonappdata}\MGO.HR — عادة C:\ProgramData\MGO.HR — بخمسة مجلدات Database/Configuration/Logs/Backups/Temporary (:57-66)؛ تخطيط legacy داخل {app} يبقى يعمل إن وُجد سلفًا: التركيبات القائمة لا تُرحَّل صامتًا (:10-15) |
| 5 | الإزالة | بلا علم uninsalwaysuninstall في [Dirs] — Inno لا يحذف مجلدًا إلا فارغًا، فبيانات المستخدم تبقى عند إزالة التثبيت (تعليق :59-62) |
| 6 | بقية القرارات | PrivilegesRequired=admin؛ أيقونة سطح المكتب اختيارية (unchecked)؛ اختصار «مجلد البرنامج وقاعدة البيانات» في مجموعة البرامج؛ التشغيل بعد التثبيت بـskipifsilent؛ الضغط lzma2/max |

---

## ملحق الوثيقة — حدود التغطية

- **ما تغطيه هذه الوثيقة**: طبقة المحرك والمثبِّت خلف شاشات النسخ/الإعداد — 1608 سطرًا في 7 ملفات من كومِيت الكود `7cfc11b` حرفيًا.
- **ما لا تغطيه**: شاشات UI الموثقة سلفًا في SYSTEM.md (§9 FrmBackupRestore، §15 عائلة الإعداد، §3 FrmSplash) وفق قاعدة FrmLogin في §1-ط؛ FrmDataTransfer (نقل البيانات — SYSTEM.md §14، موضوع مستقل)؛ بوابات FrmMain (النسخ التلقائي ومؤقّته وشريط حالته أُثبتت من FrmMain.cs كمصدر مُستدعٍ فقط).
- **ما لم يُختبر (بيئي — G5 معلق عند المالك)**: تشغيل pg_dump/pg_restore فعليًا ضد سيرفر PostgreSQL حقيقي، واستعادة فعلية على Jet، وقياسات أداء النسخ على قواعد كبيرة — التوثيق هنا قراءة كود ولا ينفذ أي من ذلك.
- **لا قرار صلاحيات معلَّق، ولا فجوة وظيفية موثقة** اكتُشفت أثناء التوثيق؛ إن ظهر شيء في مراجعة لاحقة يُعرض على المالك قبل أي تنفيذ.
