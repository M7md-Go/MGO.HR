# FORM_FUNCTION_MATRIX.md — مصفوفة الشاشات × الدوال × الطبقات

مخرج المرحلة 1 — الاستنتاجات الكلية من فحص الكود الآلي لـ 83 ملفًا (FrmMain وشاشات التفاعل الفعلية تقرأ يدويًا أحاديًا للأزرار في المرحلات التنفيذية حسب الأولوية).

## 1. نتائج الربط الطبقي (قاعدة: لا SQL في الواجهة)

| الفحص | النتيجة |
|---|---|
| نوافذ بـ SQL مباشر (OleDbCommand/SELECT/INSERT/UPDATE) | **صفر** — القاعدة محترمة في كل 83 ملفًا |
| نوافذ تستدعي HR.DAL مباشرة | **صفر** — كل الإشارات المرصودة سابقًا كانت تعليقات توثيق فقط (FrmCarryForward، FrmLeavePermissionEdit، FrmMonthlySchedule، FrmScheduleChanges) |
| نوافذ بلا أي مرجع BLL | 4: FrmPolicyVersionEdit، FrmPreviewHost، FrmRejectReason، FrmSettingEdit — نوافذ حوارات تحمل بيانات/عرض فقط (تُفحص حالة تنفيذها في الجرد) |
| فئات BLL مستخدمة من الواجهة | 39 من ~40 — تغطية ربط كاملة تقريبًا |
| شاشة أثقل ربطًا | FrmMonthlySchedule (4 BLL عبر partials: ScheduleBLL/OrganizationBLL/PublicHolidayBLL/SettingsBLL/ShiftBLL) |

## 2. شجرة فتح النوافذ (من هو الذي يفتح من)

- **FrmMain** يفتح 48 وحدة بمعرفات القائمة + FrmAbout/FrmChangePassword مباشرة.
- شجرة الأمومة: FrmEmployees→(FrmEmployeeEdit, FrmEmployeeFiles)؛ FrmLeaves→(FrmLeaveEdit, FrmLeaveBalances, FrmLeaveLedger, FrmEarlyReturn, FrmRejectReason, FrmLongLeaves)؛ FrmDevices→(FrmDeviceEdit, FrmDeviceUsers, FrmFingerprintLogs)؛ FrmFingerprintLogs→FrmManualPunch؛ FrmUsers/FrmRoles→(FrmUserEdit/FrmRoleEdit, FrmPermissions)؛ FrmDbTables→(FrmDbStructure, FrmDbTableData)؛ FrmLeavePolicies→FrmPolicyVersionEdit؛ بقية قوائم التحرير من شاشات القوائم الأب.
- **إدخال التطبيق**: Program.cs→(FrmDatabaseSetup إن لم توجد قاعدة)→FrmSplash→FrmLogin→FrmMain.

## 3. خريطة القائمة ↔ الشاشة ↔ الصلاحيات (مختصرة)

| المجموعة | العناصر (معرف → شاشة) | مفاتيح البوابة |
|---|---|---|
| ملف | dashboard→FrmDashboard، alerts→FrmAlerts، backup→FrmBackupRestore، users→FrmUsers، roles→FrmRoles، settings→FrmSettings، printsettings→FrmPrintSettings، logins→FrmLoginHistory، audit→FrmAuditLog | Backup.Execute/Restore، Users.Manage، Roles.Manage، Settings.Manage، Print.Manage، Audit.View |
| الموظفين | employees→FrmEmployees، archive→FrmArchive، org→FrmLookupManager، shifts→FrmShifts، emphistory→FrmEmployeeHistory | Employees.* (خمسة)، Archive.Execute، Org.Manage |
| الإجازات | leaves→FrmLeaves، longleaves→FrmLongLeaves، missions→FrmMissions، penalties→FrmPenalties، leavetypes→FrmLeaveTypes، longleavetypes→FrmLongLeaveTypes، balanceentry→FrmBalanceEntry | Leaves.Approve/Leave.Create/Leaves.Edit، Missions.*، Penalties.Add، Org.Manage، Leaves.Balances |
| الجداول | monthly→FrmMonthlySchedule (F6)، empschedule→FrmEmployeeSchedule، schedchanges→FrmScheduleChanges | Schedule.Edit/Approve/Unlock |
| التقارير | reports→FrmReports | Reports.View |
| الحضور | attengine→FrmAttendanceCalc، devices→FrmDevices، fplogs→FrmFingerprintLogs، fpimport→FrmFingerprintImport، holidays→FrmPublicHolidays، overtime→FrmOvertime، adjustments→FrmAdjustments، attexceptions→FrmAttendanceExceptions، rottemplates→FrmRotationTemplates [ENT2] | Attendance.*، Devices.Manage، Fingerprint.*، Schedule.RotationManage [ENT2] |
| إدارة قاعدة البيانات | dbinfo→FrmDbInfo، dbtables→FrmDbTables، dbcleanup→FrmDataCleanup، demo→FrmDemoData، license→FrmLicense [ENT2] + إعدادات الاتصال ونقل البيانات (حوارات مباشرة) | Settings.Manage، Database.Manage/Cleanup |
| عن النظام | عن النظام، المطور [تم نقل الترخيص إلى إدارة القاعدة في ENT2] | — |

## 4. الوحدات المعلقة في OpenModule بلا قائمة

| المعرف | الشاشة | الحالة |
|---|---|---|
| monthlocks | FrmMonthLocks | **[منقّح ENT2]** قابلة للوصول بفعل من قائمة «الملف» — نتيجة الجرد الأول كانت خطأً: مفوض StoreAndMenu العام يربط كل NavItem بـ OpenModule(item.Id) والبحث الحرفي عن `OpenModule("monthlocks")` لا يكشفه |
| rottemplates | FrmRotationTemplates | [جديد ENT2] قائمة «الجداول الشهرية» بمفتاح Schedule.RotationManage — قوالب أنظمة العمل الثابتة كجدولين مستقلين |
| license | FrmLicense | **[نقل ENT2]** أُنقلت من قائمة «عن النظام» إلى مجموعة «إدارة قاعدة البيانات» وفق المخطط 5.10 (miDbLicense بدلاً عن miAboutLicense) |
