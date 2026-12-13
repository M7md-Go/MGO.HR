# BASELINE_REPORT.md — تثبيت خط الأساس (المرحلة 0)

| البند | القيمة |
|---|---|
| الوثيقة | خط الأساس المرجعي لتطوير MGO.HR Enterprise Evolution |
| الإصدار المرجعي | **2.3.9** — وسم `v2.3.9` |
| الكومِيت المرجعي | `240d01e` (TS8 — phase 8, Testing and Stabilization) |
| الفرع المعتمد لخط الأساس | `vibe/moderntime2-phase1-audit-5a98c5` (سلالة وسم v2.3.9) |
| تاريخ التوثيق | 2026-12-13 |
| قرار الاعتماد | اعتمد المستخدم سلالة وسم v2.3.9 كخط أساس للمرحلة 0 |

> **قرار معماري مسجَّل:** وُجدت سلالتان في المستودع. `master` نسخة مصغّرة (.NET 4.0، Access فقط، 6 مشاريع، 61 نموذجًا) لا تطابق المخطط؛ سلالة وسم `v2.3.9` هي التي تطابقه حرفيًا (.NET 4.8، Access + PostgreSQL، 8 مشاريع، كل نوافذ خريطة الوحدات). اعتُمدت الثانية بموافقة صاحب المنتج. هذا القرار يوجب إعادة تنظيم الفروع قبل بدء المرحلة 1 (انظر المخاطر).

---

## 1. حالة البناء والاختبارات

### 1.1 البناء

- **آلية البناء الوحيدة المتاحة:** GitHub Actions على `windows-latest` (`Build` workflow). لا توجد بيئة بناء محلية لـ WinForms/.NET Framework في بيئة التطوير الحالية (Linux بلا MSBuild/Mono) — أي تحقق بناء إضافي يتم عبر CI.
- **آخر تشغيل على خط الأساس:** Run `49071273095` على وسم `v2.3.9` — **Success** (1m17s)، Release / x86 / .NET Framework 4.8.
- **الأخطاء:** 0.
- **التحذيرات:** 6 تحذيرات `CS0108` (إخفاء عضو موروث):
  - `LicenseStudio/FrmCompanyDialog.cs(13,23)` — `CompanyName` يخفي `Control.CompanyName`
  - `HR.UI/UI/FrmLookupManager.cs(427,27)` — `LookupEditDialog.Name` يخفي `Control.Name`
  - `HR.UI/UI/ReasonDialog.cs(74,30)` — `Show(IWin32Window)` يخفي `Form.Show(IWin32Window)`
  - (تكرار السطور الموازية في سجل MSBuild للمشاريع نفسها)
  - هذه التحذيرات **سابقة لخط الأساس** وتُعالج ضمن تحسينات UI (المرحلة 3) لا كجزء من خط الأساس.

### 1.2 الاختبارات (HR.Tests)

- مشروع اختبارات مستقل (Console harness نقي — بلا قاعدة بيانات أو نظام ملفات) يُبنى ويُشغَّل تلقائيًا في كل Push/PR.
- حالة خط الأساس: **نجاح كامل (QA 153 اختبارًا)** وفق كومِيت المرحلة 8.
- ملفات الاختبار (21): `ArabicDataTests`, `AttendanceEngineTests`, `DalSignatureTests`, `DatabaseConfigTests`, `DatabaseSetupBllTests`, `DataTransferTests`, `EngineFixtures`, `LeaveEngineTests`, `LeaveOpsTests`, `LeaveWorkflowTests`, `LicenseStudioTests`, `LicenseTests`, `MonthLockTests`, `PasswordHasherTests`, `PostgreSqlSchemaUpgradesTests`, `PostgreSqlSqlTranslatorTests`, `Program`, `ScheduleRulesTests`, `SecurityGuardTests`, `TestHarness`.
- **فجوة موثقة (من جدول الصدق في `CHANGELOG_REFACTORING.md`):** اختبارات التكامل الحقيقية على Access/PostgreSQL واختبارات Transaction/Rollback **لم تُنفَّذ** — لا محرك Jet/PostgreSQL في CI. السيناريوهات اليدوية في `Docs/TEST_SCENARIOS.md` و`MIGRATION_GUIDE.md`. أي تغيير مستقبلي في طبقة البيانات يلزم بتنفيذ هذه الاختبارات يدويًا قبل الاعتماد.

## 2. بنية الحل

المشاريع (8) كما في `ModernTime.sln` — تُطابق قائمة المخطط بدون أي مشروع جديد:

| المشروع | المسؤولية | حجم خط الأساس |
|---|---|---|
| HR.Entities | كيانات | 67 ملفًا |
| HR.Helpers | أدوات مشتركة (AppContext, Logger, PasswordHasher, TimeHelper…) | 7 ملفات |
| HR.DAL | الوصول لـ Access + PostgreSQL (Providers/Dialects) | 29+ ملفًا |
| HR.BLL | قواعد العمل والصلاحيات | 31+ ملفًا |
| HR.Services | المحركات (AttendanceEngine, DashboardEngine, ReportEngine, ExcelWriter, ZkGateway) | 6 ملفات |
| HR.UI | الواجهات (WinForms) | 70+ ملفًا |
| HR.Tests | اختبارات الانحدار النقية | 21 ملفًا |
| LicenseStudio | أداة المطور للترخيص (تُسلَّم منفصلة، لا تدخل حزمة العميل) | مستقل |

مجلدات إضافية خارج الحل: `Installer/` (Inno Setup), `Tools/` (سكربتات PowerShell), `Database/`.

## 3. حالة قواعد البيانات

| البند | Access | PostgreSQL |
|---|---|---|
| مخطط | `Database/ModernTime_Schema.sql` — 49 جدولًا | `Database/PostgreSQL_Schema.sql` — 50 جدولًا |
| المحرك | Jet OLEDB 4.0 (MDB, x86) | Npgsql 4.1.14 (تحميل وقت تشغيل، بلا مرجع تصريحي) |
| نقل البيانات | `FrmDataTransfer` (Access → PostgreSQL) | — |
| التفريق اللهجات | `HR.DAL/Abstractions` + `Providers/` (Access/PostgreSQL Dialect+Provider) | نفسه |
| اختبار التكامل الفعلي | **غير منفَّذ** (بيئة التطوير بلا قواعد بيانات) | **غير منفَّذ** |

توافق المزودين مغطى باختبارات نقية (ترجمة SQL، علامات الاقتباس، TOP/LIMIT، Now()، placeholders — DB01–DB43) لكن ليس بتنفيذ حقيقي.

## 4. جرد النوافذ (خريطة أولية)

83 ملف نموذج في `HR.UI/UI/` (منها 3 Partial Classes لـ `FrmMonthlySchedule`). نوافذ القائمة المسجلة (`NavItem`): **45 مدخلًا** مربوطًا بالصلاحيات عبر `StoreAndMenu`.

### 4.1 تطابق خريطة المخطط

جميع النوافذ المذكورة في خريطة توزيع النوافذ (القسم 6 من المخطط) **موجودة فعليًا** في خط الأساس، منها: `FrmDashboard, FrmAlerts, FrmEmployees, FrmEmployeeEdit, FrmEmployeeHistory, FrmEmployeeFiles, FrmArchive, FrmShifts, FrmShiftEdit, FrmMonthlySchedule, FrmEmployeeSchedule, FrmScheduleChanges, FrmMonthLocks, FrmDevices, FrmDeviceUsers, FrmFingerprintLogs, FrmFingerprintImport, FrmAttendanceCalc, FrmAttendanceExceptions, FrmAdjustments, FrmManualPunch, FrmPublicHolidays, FrmLeaves, FrmLeaveEdit, FrmLeaveBalances, FrmLeaveLedger, FrmLeaveTypes, FrmLeavePolicies, FrmPolicyVersionEdit, FrmLongLeaves, FrmLongLeaveTypes, FrmEarlyReturn, FrmPartTime, FrmCarryForward, FrmFiscalYears, FrmLeavePermissions, FrmMissions, FrmOvertime, FrmPenalties, FrmReports, FrmUsers, FrmRoles, FrmPermissions, FrmAuditLog, FrmLoginHistory, FrmSettings, FrmDatabaseSettings, FrmDatabaseSetup, FrmBackupRestore, FrmDataTransfer, FrmDbInfo, FrmDbTables, FrmDbStructure, FrmDbTableData, FrmDataCleanup, FrmLicense, FrmAbout`.

نوافذ إضافية قائمة غير مذكورة في الخريطة (تحتاج تصنيفًا في المرحلة 1): `FrmLookupManager` (الهيكل التنظيمي)، `FrmBalanceEntry` (إدخال أرصدة جماعي)، `FrmDemoData`، `FrmDeviceEdit`، `FrmHolidayEdit`، `FrmLeaveTypeEdit`، `FrmLeavePermissionEdit`، `FrmPartTimeEdit`، `FrmLongLeaveEdit/TypeEdit`، `FrmMissionEdit`، `FrmPenaltyEdit`، `FrmPreviewHost`، `FrmPrintSettings`، `FrmRejectReason`، `FrmRoleEdit`، `FrmSettingEdit`، `FrmUserEdit`، `FrmChangePassword`، `FrmLogin`، `FrmSplash`.

### 4.2 ملاحظة الخريطة

النوافذ المولِّدة (Edit/Detail dialogs) مدمجة مع نوافذ الإدارة الأم — لا حاجة لنافذة جديدة لكل عنصر، وهو ما يقره المخطط.

## 5. القائمة العلوية الحالية (Top Navigation)

8 مجموعات عليا في `FrmMain.BuildMenu()` (RTL، مبني برمجيًا):

| المجموعة | المحتويات (مرتبطة بالصلاحيات) |
|---|---|
| ملف | لوحة التحكم، التنبيهات، النسخ الاحتياطي، المستخدمون، الأدوار، الإعدادات، إعدادات الطباعة، أقفال الأشهر، سجل الدخول، سجل العمليات، كلمة المرور، خروج |
| الموظفين | إدارة الموظفين، الأرشيف، الهيكل التنظيمي، الورديات، سجل تاريخ الموظف |
| الإجازات | الطلبات، طويلة المدة، المأموريات، الجزاءات، الأنواع، أنواع طويلة، إدخال الأرصدة، الأذونات بالساعات، العمل بعض الوقت، السياسات، السنوات المالية، الترحيل |
| الجداول الشهرية | الجدول الشهري، تعديل جدول موظف، طلبات تعديل الورديات |
| التقارير | مركز التقارير |
| الحضور والانصراف | المحرك، الأجهزة، سجلات البصمات، استيراد Excel، العطل، الإضافي، التسويات، الاستثناءات |
| إدارة قاعدة البيانات | نوع DB والاتصال، نقل البيانات، معلومات DB، الجداول، التنظيف، بيانات تجريبية |
| عن النظام والمطور | عن النظام، المطور، الترخيص والتفعيل |

**فجوة مقابل تقسيم المخطط (المرحلة 3):** لا توجد مجموعة مستقلة لـ "المعاملات الإدارية" (المأموريات ضمن الإجازات حاليًا)، ولا مجموعة "المستخدمون والأمان" مستقلة (ضمن "ملف")، والإعدادات مخلوطة مع الوظائف التشغيلية في "ملف". إعادة التنظيم مطلوبة دون تغيير الوظائف.

## 6. سجل الصلاحيات

~135 مفتاح صلاحية مميزًا، مطبق في BLL (حرس أول) ومطابق لأزرار UI. فئات: Employees, Archive, Org, Schedule (Edit/Save/Submit/Approve/Reject/Lock/Unlock/SaveLocked), System.MonthLock, Attendance (Engine/Recalculate/Edit/ApproveAdjust/Holidays/Overtime), Fingerprint (Download/ReadUsers/Test/Import/ExcelImport/AutoDownload/ManualEntry), Leave/Leaves (Create/Approve/Reject/Post/CancelPosted/AdjustBalance/CarryForward/EarlyReturn/PartTime/Permission/Policy/FiscalYear…), Missions/Mission, Penalties/Penalty, Overtime (Approve/Reject), Reports.View, Users, Roles, Audit.View, Settings, Database (Manage/Cleanup/EngineSetup), Backup, Print, Archive.Execute.

ملاحظة المرحلة 1: توجد ازدواجية تسمية (`Leaves.*` مقابل `Leave.*`، `Penalties.*` مقابل `Penalty.*`، `Missions.*` مقابل `Mission.*`) — تحتاج توحيدًا مدروسًا مع ترحيل البيانات، لا تعديلًا أعمى.

## 7. الهيكل البرمجي مقابل المخطط

| متطلب المخطط | الحالة |
|---|---|
| الاحتفاظ بالمشاريع الثمانية | ✅ مطابق تمامًا |
| لا مشاريع جديدة (Domain/Infrastructure) | ✅ |
| دعم Access + PostgreSQL | ✅ قائم (مع فجوة اختبار التكامل الواقعي) |
| Top Navigation + Workspace Tabs | ✅ قائم (MDI + TabControl مزامَن؛ يحتاج تطوير حالات غير محفوظة/تكرار الشاشات — المرحلة 3) |
| Theme.cs ومساعداته | ✅ موجود (273 سطرًا) — أساس النظام البصري الموحد |
| C# 5 (قيود الصياغة) | ✅ مطلوب في الفحص الآلي (`SecurityGuardTests`/فحوص المرحلة 13) — أي كود جديد يلتزم به |

## 8. المخاطر المسجلة

| # | الخطر | الأثر | التخفيف |
|---|---|---|---|
| R1 | انقسام المستودع: `master` (مصغّر، قديم) وسلالة v2.3.9 (كاملة) غير مدمجتين وغير مطلق أحدهما من الآخر | العمل على فرع خاطئ يفقد PostgreSQL/HR.Tests/LicenseStudio | اعتماد سلالة v2.3.9 رسميًا (تم)، وتحديد فرع تطوير مؤسسي واحد منها قبل المرحلة 1 |
| R2 | لا بيئة بناء/تشغيل محلية لـ WinForms | لا تحقق تشغيلي يدوي من هذه البيئة | الاعتماد على CI (أخضر) + اختبارات نقية + سيناريوهات يدوية موثقة على أجهزة Windows |
| R3 | اختبارات التكامل Access/PostgreSQL غير منفَّذة | تغييرات DAL قد لا تُكتشف | إلزام تشغيل سيناريوهات `TEST_SCENARIOS.md` قبل أي مرحلة تمس طبقة البيانات (قاعدة قبول المخطط) |
| R4 | تحذيرات CS0108 السابقة | ضجيج مستقبلي | معالجتها ضمن المرحلة 3 |
| R5 | ازدواجية مفاتيح الصلاحيات (Leaves/Leave…) | تعقيد الصلاحيات الموسعة | توثيق مصفوفة كاملة في المرحلة 1 قبل أي تعديل |

## 9. خط الأساس القابل للتراجع

- **نقطة المرجع:** وسم `v2.3.9` → كومِيت `240d01e`. أي مرحلة لاحقة تبدأ منه، والتراجع = العودة إلى الوسم أو revert أحادي كما هو معتمد في سجل المرحلة 8.
- فرع العمل الأول بعد هذا التقرير يُنشأ من سلالة الوسم نفسها.

## 10. الخطوة التالية (المرحلة 1)

جرد الوظائف: مراجعة كل Form وعناصر القوائم والأزرار، ربطها بـ BLL/DAL/الجداول والصلاحيات، وتصنيفها (منفذة/جزئية/مخفية/مكررة/مهجورة) — المخرجات: `ENTERPRISE_FEATURE_INVENTORY.md`, `FORM_FUNCTION_MATRIX.md`, `FEATURE_GAPS.md`. لا تعديل لأي شاشة قبل اكتمال هذا الجرد (قاعدة المخطط).
