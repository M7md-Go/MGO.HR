# V251_UI_INVENTORY — Actual WinForms Inventory (Phase 05)

- Total forms: **63**
- Forms listed in `FrmPreviewHost` (DEBUG only): **26**; not listed: **37**
- All forms call `Theme.Apply`; RTL and theme are therefore present, with MDI-specific handling in `FrmMain`.
- No automated WinForms UI test framework exists; every visual/responsive check remains manual or Blocked.
- Sizes are extracted from form properties; dynamic sizes are marked explicitly.

| Form | File | Category | Default size | Min size | RTL | Theme | Dependencies | Permissions | Test needs | Preview | Automated |
|---|---|---|---|---|---|---|---|---|---|---|---|
| FrmAbout | HR.UI/UI/FrmAbout.cs | حول النظام | 520×430 | - | Yes | Yes | Helpers | القائمة + حراسة BLL | مباشرة | No | لا — اختبار UI يدوي |
| FrmAdjustmentEdit | HR.UI/UI/FrmAdjustmentEdit.cs | التعديلات | 470×440 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + سجل اختبار (تعديل) أو null (إضافة) | No | لا — اختبار UI يدوي |
| FrmAdjustments | HR.UI/UI/FrmAdjustments.cs | التعديلات | 1080×580 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + بيانات اختبار | No | لا — اختبار UI يدوي |
| FrmAlerts | HR.UI/UI/FrmAlerts.cs | الإدارة والإعدادات | 860×520 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + بيانات اختبار | No | لا — اختبار UI يدوي |
| FrmArchive | HR.UI/UI/FrmArchive.cs | الإدارة والإعدادات | 980×580 | - | Yes | Yes | BLL/Entities/Helpers | Archive.Execute | جلسة + صلاحيات + بيانات اختبار | Yes (DEBUG) | لا — اختبار UI يدوي |
| FrmAttendanceCalc | HR.UI/UI/FrmAttendanceCalc.cs | الحضور والأجهزة | 1050×620 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + بيانات + جهاز/خدمة ZKTeco | Yes (DEBUG) | لا — اختبار UI يدوي |
| FrmAttendanceExceptions | HR.UI/UI/FrmAttendanceExceptions.cs | الحضور والأجهزة | 1040×560 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + بيانات اختبار | No | لا — اختبار UI يدوي |
| FrmAuditLog | HR.UI/UI/FrmAuditLog.cs | الإدارة والإعدادات | 1050×600 | - | Yes | Yes | BLL/Entities/Helpers | Audit.View | جلسة + صلاحيات + بيانات اختبار | Yes (DEBUG) | لا — اختبار UI يدوي |
| FrmBackupRestore | HR.UI/UI/FrmBackupRestore.cs | الإدارة والإعدادات | 980×660 | - | Yes | Yes | BLL/Entities/Helpers | Backup.Execute / Backup.Restore | جلسة + صلاحيات + بيانات اختبار | Yes (DEBUG) | لا — اختبار UI يدوي |
| FrmBalanceEntry | HR.UI/UI/FrmBalanceEntry.cs | الإجازات | 900×580 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + سجل اختبار (تعديل) أو null (إضافة) | No | لا — اختبار UI يدوي |
| FrmChangePassword | HR.UI/UI/FrmChangePassword.cs | المستخدمون والصلاحيات | 420×190 | - | Yes | Yes | BLL/Helpers | المستخدم الحالي؛ Users.Manage للآخرين | جلسة مسجلة + كلمة مرور حالية | No | لا — اختبار UI يدوي |
| FrmDashboard | HR.UI/UI/FrmDashboard.cs | الهيكل العام | 1150×740 | - | Yes | Yes | BLL/Entities/Helpers/Services | القائمة + حراسة BLL | جلسة + صلاحيات + بيانات اختبار | Yes (DEBUG) | لا — اختبار UI يدوي |
| FrmDataCleanup | HR.UI/UI/FrmDataCleanup.cs | الإدارة والإعدادات | 520×430 | - | Yes | Yes | BLL/Helpers | Database.Cleanup | جلسة + صلاحيات + بيانات اختبار | No | لا — اختبار UI يدوي |
| FrmDbInfo | HR.UI/UI/FrmDbInfo.cs | الإدارة والإعدادات | 1000×600 | - | Yes | Yes | BLL/Helpers | Database.Manage | جلسة + صلاحيات + بيانات اختبار | No | لا — اختبار UI يدوي |
| FrmDbStructure | HR.UI/UI/FrmDbStructure.cs | الإدارة والإعدادات | 760×560 | - | Yes | Yes | BLL/Helpers | Database.Manage | جلسة + صلاحيات + بيانات اختبار | No | لا — اختبار UI يدوي |
| FrmDbTableData | HR.UI/UI/FrmDbTableData.cs | الإدارة والإعدادات | 900×560 | - | Yes | Yes | BLL/Entities/Helpers/Services | Database.Manage | جلسة + صلاحيات + بيانات اختبار | No | لا — اختبار UI يدوي |
| FrmDbTables | HR.UI/UI/FrmDbTables.cs | الإدارة والإعدادات | 820×580 | - | Yes | Yes | BLL/Helpers | Database.Manage | جلسة + صلاحيات + بيانات اختبار | No | لا — اختبار UI يدوي |
| FrmDemoData | HR.UI/UI/FrmDemoData.cs | الإدارة والإعدادات | 860×560 | - | Yes | Yes | BLL/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + بيانات اختبار | No | لا — اختبار UI يدوي |
| FrmDeviceEdit | HR.UI/UI/FrmDeviceEdit.cs | الحضور والأجهزة | 470×300 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + بيانات + جهاز/خدمة ZKTeco | Yes (DEBUG) | لا — اختبار UI يدوي |
| FrmDeviceUsers | HR.UI/UI/FrmDeviceUsers.cs | الحضور والأجهزة | 760×500 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + بيانات + جهاز/خدمة ZKTeco | No | لا — اختبار UI يدوي |
| FrmDevices | HR.UI/UI/FrmDevices.cs | الحضور والأجهزة | 1000×560 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + بيانات + جهاز/خدمة ZKTeco | Yes (DEBUG) | لا — اختبار UI يدوي |
| FrmEmployeeEdit | HR.UI/UI/FrmEmployeeEdit.cs | الموظفون | 760×ارتفاع ديناميكي | 800×540 | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + سجل اختبار (تعديل) أو null (إضافة) | Yes (DEBUG) | لا — اختبار UI يدوي |
| FrmEmployeeFiles | HR.UI/UI/FrmEmployeeFiles.cs | الموظفون | 640×500 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + بيانات اختبار | No | لا — اختبار UI يدوي |
| FrmEmployeeHistory | HR.UI/UI/FrmEmployeeHistory.cs | الموظفون | 1000×560 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + بيانات اختبار | No | لا — اختبار UI يدوي |
| FrmEmployeeSchedule | HR.UI/UI/FrmEmployeeSchedule.cs | الموظفون | 760×620 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + بيانات اختبار | No | لا — اختبار UI يدوي |
| FrmEmployees | HR.UI/UI/FrmEmployees.cs | الموظفون | 1040×620 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + بيانات اختبار | Yes (DEBUG) | لا — اختبار UI يدوي |
| FrmFingerprintLogs | HR.UI/UI/FrmFingerprintLogs.cs | الحضور والأجهزة | 1050×600 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + بيانات + جهاز/خدمة ZKTeco | Yes (DEBUG) | لا — اختبار UI يدوي |
| FrmHolidayEdit | HR.UI/UI/FrmHolidayEdit.cs | الورديات والجدولة | 440×210 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + سجل اختبار (تعديل) أو null (إضافة) | No | لا — اختبار UI يدوي |
| FrmLeaveBalances | HR.UI/UI/FrmLeaveBalances.cs | الإجازات | 720×ارتفاع ديناميكي | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + سجل اختبار (تعديل) أو null (إضافة) | Yes (DEBUG) | لا — اختبار UI يدوي |
| FrmLeaveEdit | HR.UI/UI/FrmLeaveEdit.cs | الإجازات | 470×400 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + سجل اختبار (تعديل) أو null (إضافة) | Yes (DEBUG) | لا — اختبار UI يدوي |
| FrmLeaveTypeEdit | HR.UI/UI/FrmLeaveTypeEdit.cs | الإجازات | 440×260 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + سجل اختبار (تعديل) أو null (إضافة) | No | لا — اختبار UI يدوي |
| FrmLeaveTypes | HR.UI/UI/FrmLeaveTypes.cs | الإجازات | 900×540 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + بيانات اختبار | No | لا — اختبار UI يدوي |
| FrmLeaves | HR.UI/UI/FrmLeaves.cs | الإجازات | 1050×600 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + بيانات اختبار | Yes (DEBUG) | لا — اختبار UI يدوي |
| FrmLogin | HR.UI/UI/FrmLogin.cs | المستخدمون والصلاحيات | 400×230 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | مباشرة + مستخدم اختبار | No | لا — اختبار UI يدوي |
| FrmLoginHistory | HR.UI/UI/FrmLoginHistory.cs | الإدارة والإعدادات | 950×550 | - | Yes | Yes | BLL/Entities/Helpers | Audit.View | جلسة + صلاحيات + بيانات اختبار | Yes (DEBUG) | لا — اختبار UI يدوي |
| FrmLongLeaveEdit | HR.UI/UI/FrmLongLeaveEdit.cs | الإجازات | 470×470 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + سجل اختبار (تعديل) أو null (إضافة) | No | لا — اختبار UI يدوي |
| FrmLongLeaveTypeEdit | HR.UI/UI/FrmLongLeaveTypeEdit.cs | الإجازات | 460×330 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + سجل اختبار (تعديل) أو null (إضافة) | No | لا — اختبار UI يدوي |
| FrmLongLeaveTypes | HR.UI/UI/FrmLongLeaveTypes.cs | الإجازات | 940×540 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + بيانات اختبار | No | لا — اختبار UI يدوي |
| FrmLongLeaves | HR.UI/UI/FrmLongLeaves.cs | الإجازات | 1050×600 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + بيانات اختبار | No | لا — اختبار UI يدوي |
| FrmLookupManager | HR.UI/UI/FrmLookupManager.cs | الإدارة والإعدادات | 900×560 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + بيانات اختبار | Yes (DEBUG) | لا — اختبار UI يدوي |
| FrmMain | HR.UI/UI/FrmMain.cs | الهيكل العام | 1200×720 | - | Yes | Yes | BLL/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات | No | لا — اختبار UI يدوي |
| FrmMissionEdit | HR.UI/UI/FrmMissionEdit.cs | المأموريات | 470×470 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + سجل اختبار (تعديل) أو null (إضافة) | Yes (DEBUG) | لا — اختبار UI يدوي |
| FrmMissions | HR.UI/UI/FrmMissions.cs | المأموريات | 1050×600 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + بيانات اختبار | Yes (DEBUG) | لا — اختبار UI يدوي |
| FrmMonthlySchedule | HR.UI/UI/FrmMonthlySchedule.cs | الورديات والجدولة | 1240×660 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + بيانات اختبار | Yes (DEBUG) | لا — اختبار UI يدوي |
| FrmOvertime | HR.UI/UI/FrmOvertime.cs | الورديات والجدولة | 1000×560 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + بيانات اختبار | No | لا — اختبار UI يدوي |
| FrmPenalties | HR.UI/UI/FrmPenalties.cs | الجزاءات | 1050×600 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + بيانات اختبار | Yes (DEBUG) | لا — اختبار UI يدوي |
| FrmPenaltyEdit | HR.UI/UI/FrmPenaltyEdit.cs | الجزاءات | 470×420 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + سجل اختبار (تعديل) أو null (إضافة) | Yes (DEBUG) | لا — اختبار UI يدوي |
| FrmPermissions | HR.UI/UI/FrmPermissions.cs | المستخدمون والصلاحيات | 760×700 | - | Yes | Yes | BLL/Entities/Helpers | Roles.Manage / Users.Manage | جلسة + صلاحيات + بيانات اختبار | Yes (DEBUG) | لا — اختبار UI يدوي |
| FrmPreviewHost | HR.UI/UI/FrmPreviewHost.cs | الإدارة والإعدادات | 430×160 | - | Yes | Yes | Helpers | القائمة + حراسة BLL | DEBUG + تهيئة قاعدة | No | لا — اختبار UI يدوي |
| FrmPrintSettings | HR.UI/UI/FrmPrintSettings.cs | الإدارة والإعدادات | 960×640 | - | Yes | Yes | BLL/Helpers | Settings.Manage / Print.Manage | جلسة + صلاحيات + بيانات اختبار | No | لا — اختبار UI يدوي |
| FrmPublicHolidays | HR.UI/UI/FrmPublicHolidays.cs | الورديات والجدولة | 880×560 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + بيانات اختبار | No | لا — اختبار UI يدوي |
| FrmRejectReason | HR.UI/UI/FrmRejectReason.cs | النوافذ المنبثقة | 420×150 | - | Yes | Yes | Helpers | القائمة + حراسة BLL | مباشرة مع Callback | No | لا — اختبار UI يدوي |
| FrmReports | HR.UI/UI/FrmReports.cs | التقارير | 1150×640 | - | Yes | Yes | BLL/Entities/Helpers/Services | Report keys + AdminReportKeys | جلسة + صلاحيات + بيانات اختبار | Yes (DEBUG) | لا — اختبار UI يدوي |
| FrmRoleEdit | HR.UI/UI/FrmRoleEdit.cs | المستخدمون والصلاحيات | 380×160 | - | Yes | Yes | BLL/Entities/Helpers | Roles.Manage | جلسة + صلاحيات + سجل اختبار (تعديل) أو null (إضافة) | No | لا — اختبار UI يدوي |
| FrmRoles | HR.UI/UI/FrmRoles.cs | المستخدمون والصلاحيات | 640×500 | - | Yes | Yes | BLL/Entities/Helpers | Roles.Manage | جلسة + صلاحيات + بيانات اختبار | No | لا — اختبار UI يدوي |
| FrmScheduleChanges | HR.UI/UI/FrmScheduleChanges.cs | الورديات والجدولة | 900×560 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + بيانات اختبار | No | لا — اختبار UI يدوي |
| FrmSettingEdit | HR.UI/UI/FrmSettingEdit.cs | الإدارة والإعدادات | 440×210 | - | Yes | Yes | Helpers | Settings.Manage | جلسة + صلاحيات + سجل اختبار (تعديل) أو null (إضافة) | No | لا — اختبار UI يدوي |
| FrmSettings | HR.UI/UI/FrmSettings.cs | الإدارة والإعدادات | 1000×600 | - | Yes | Yes | BLL/Entities/Helpers | Settings.Manage | جلسة + صلاحيات + بيانات اختبار | Yes (DEBUG) | لا — اختبار UI يدوي |
| FrmShiftEdit | HR.UI/UI/FrmShiftEdit.cs | الورديات والجدولة | 480×360 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + سجل اختبار (تعديل) أو null (إضافة) | Yes (DEBUG) | لا — اختبار UI يدوي |
| FrmShifts | HR.UI/UI/FrmShifts.cs | الورديات والجدولة | 1000×560 | - | Yes | Yes | BLL/Entities/Helpers | القائمة + حراسة BLL | جلسة + صلاحيات + بيانات اختبار | Yes (DEBUG) | لا — اختبار UI يدوي |
| FrmSplash | HR.UI/UI/FrmSplash.cs | الهيكل العام | 560×300 | - | Yes | Yes | BLL/Entities | القائمة + حراسة BLL | مباشرة | No | لا — اختبار UI يدوي |
| FrmUserEdit | HR.UI/UI/FrmUserEdit.cs | المستخدمون والصلاحيات | 470×330 إضافة / 470×240 تعديل | - | Yes | Yes | BLL/Entities/Helpers | Users.Manage | جلسة + صلاحيات + سجل اختبار (تعديل) أو null (إضافة) | No | لا — اختبار UI يدوي |
| FrmUsers | HR.UI/UI/FrmUsers.cs | المستخدمون والصلاحيات | 1000×560 | - | Yes | Yes | BLL/Entities/Helpers | Users.Manage | جلسة + صلاحيات + بيانات اختبار | Yes (DEBUG) | لا — اختبار UI يدوي |
