# ENTERPRISE_FEATURE_INVENTORY.md — جرد الوظائف

مخرج المرحلة 1 من مخطط المنتج المؤسسي — مولّد من قراءة الكود الفعلي على الالتزام `956e5fa` (فوق وسم v2.3.9). مصادر الجرد: 83 ملف Frm* في HR.UI/UI، مادة OpenModule في FrmMain، ومجموعات NavItem الثمان مع مفاتيح الصلاحيات.

**تحديث تدقيق ENTERPRISE AUDIT (`29d1bf4`، رأس فرع `vibe/moderntime2-phase1-audit-5a98c5`):** أُضيفت صفوف FrmRotationTemplates/FrmRotationTemplateEdit (ENT2، جدولا RotationTemplates + RotationTemplateItems على المحركين) وFrmEmployeeFile (ENT4b، مركز عرض ملف الموظف بـ 11 تبويبًا، يُفتح من FrmEmployees فقط)، وقسم جديد في نهاية الملف "قدرات خلفية بلا واجهة أو نائمة": وحدة SickCycle بلا أي مستدعٍ خارج منطق محرك الإجازات عبر السياسات، وأداتا LicenseStudio وHR.Tests خارج ModernTime.sln، وفجوة تغطية مركز التنبيهات. إجمالي النوافذ على رأس الفرع: **86 شاشة Frm*** (95 ملفًا في HR.UI/UI).

تصنيف الحالة: [م] منفذة ومرئية بالقائمة · [د] ديالوج تحرير يُفتح من شاشة أم · [مخ] مخفية/غير قابلة للوصول · [ب] بنية تشغيل (دخول/إطار)

تصحيح ENT2: صف FrmMonthLocks أعلاه تم تصحيحه من [مخ] إلى [م] — النتيجة الأولية كانت خطأً لأن البحث الآلي عن استدعاء حرفي لـ OpenModule("معرّف") لا يرى مفوض StoreAndMenu العام الذي يربط كل NavItem بـ OpenModule(item.Id) داخل FrmMain (FrmMain.cs:318). كما أُضيف في ENT2: FrmRotationTemplates (قوالب أنظمة العمل الثابتة، معرّف rottemplates، مفتاح Schedule.RotationManage) وتم نقل FrmLicense إلى مجموعة إدارة قاعدة البيانات وفق المخطط 5.10.


## إطار التطبيق

| الشاشة | العنوان | الحالة | معرف القائمة | الأصناف BLL المستخدمة | مفاتيح الصلاحية الظاهرة |
|---|---|---|---|---|---|
| FrmAbout | Modern Time | [ب] |  | LicenseBLL | FrmAbout.OpenRepo |
| FrmMain | المستخدم:  | [ب] |  | AlertsBLL, BackupBLL, FingerprintBLL, LicenseBLL, UserBLL | Archive.Execute, Attendance.ApproveAdjust, Attendance.Edit, Attendance.Engine, Attendance.Holidays, Attendance.Overtime … |
| FrmSplash | Modern Time | [ب] |  | BackupBLL, LicenseBLL | — |

## الرئيسية

| الشاشة | العنوان | الحالة | معرف القائمة | الأصناف BLL المستخدمة | مفاتيح الصلاحية الظاهرة |
|---|---|---|---|---|---|
| FrmAlerts | مركز التنبيهات — المتطلبات بانتظار الإجراء | [م] | `alerts` | AlertsBLL | — |
| FrmDashboard | لوحة التحكم — مؤشرات الحضور والغياب والبصمة والأجهزة | [م] | `dashboard` | OrganizationBLL, AlertsBLL | FrmDashboard.LoadDepartments, FrmDashboard.ReloadAlerts, FrmDashboard.OpenAlertModule, FrmDashboard.RefreshCharts, FrmDashboard.Reload |

## شؤون العاملين

| الشاشة | العنوان | الحالة | معرف القائمة | الأصناف BLL المستخدمة | مفاتيح الصلاحية الظاهرة |
|---|---|---|---|---|---|
| FrmArchive | أرشفة البيانات القديمة — تصدير ثم تفريغ آمن | [م] | `archive` | ArchiveBLL | Arch.ActivePeriodDays, Archive.Execute, FrmArchive.LoadLog, FrmArchive.OnArchiveClick, FrmArchive.OnPreviewClick |
| FrmEmployeeEdit | اختيار صورة… | [د] |  | EmployeeBLL, OrganizationBLL | FrmEmployeeEdit.OnPickPhotoClick, FrmEmployeeEdit.OnSaveClick, FrmEmployeeEdit.SetPhoto |
| FrmEmployeeFile | ملف الموظف — مركز عرض من 11 تبويبًا (أساسية/وظيفية/هيكل/تاريخ وظيفي/جدول/حضور/إجازات/مأموريات وأذونات/جزاءات وإضافي/مستندات/سجل تغييرات) — قراءة فقط ولا يعالج عمليات؛ كل قسم معزول try/catch وبوابات AnyOf موجودة | [م] | — (يُفتح من FrmEmployees فقط: زر شريط الأدوات + قائمة السياق) | AttendanceBLL, EmployeeBLL, EmployeeHistoryBLL, EmployeeFileBLL, LeaveBLL, LeavePermissionBLL, LeaveWorkflowBLL, MissionBLL, OvertimeBLL, OrganizationBLL, PenaltyBLL, ScheduleBLL, UserNames | Employees.View (دخول) + مفاتيح AnyOf لكل تبويب حسب Wireframe 03 |
| FrmEmployeeFiles | مرفقات الموظف:  | [د] |  | EmployeeFileBLL | Employees.Edit, Employees.Files, FrmEmployeeFiles.OnAddClick, FrmEmployeeFiles.OnDeleteClick, FrmEmployeeFiles.OnOpenClick, FrmEmployeeFiles.Reload |
| FrmEmployeeHistory | سجل تاريخ الموظف — كل تغييرات الحالة والحقول المُتتبَّعة مع القيم قبل وبعد | [م] | `emphistory` | EmployeeHistoryBLL | FrmEmployeeHistory.Reload |
| FrmEmployeeSchedule | تعديل جدول موظف واحد لأيام محددة — مثال: تصحيح وردية يوم الإجازة. الحفظ يمر بقواعد الجداول وقفل الشهر وسجل العمليات | [م] | `empschedule` | EmployeeBLL, PublicHolidayBLL, ScheduleBLL | FrmEmployeeSchedule.OnSaveClick, FrmEmployeeSchedule.Reload, FrmEmployeeSchedule.Reload.Holidays, Schedule.Edit |
| FrmEmployees | إدارة الموظفين | [م] | `employees` | EmployeeBLL, OrganizationBLL | Employees.Add, Employees.Archive, Employees.Edit, FrmEmployees.OnActivateClick, FrmEmployees.OnAddClick, FrmEmployees.OnArchiveClick … |
| FrmLookupManager | إدارة الهيكل التنظيمي | [م] | `org` | OrganizationBLL | FrmLookupManager.OnAddClick, FrmLookupManager.OnDeleteClick, FrmLookupManager.OnEditClick, FrmLookupManager.OnToggleClick, FrmLookupManager.Reload, Org.Manage |

## الجداول والورديات

| الشاشة | العنوان | الحالة | معرف القائمة | الأصناف BLL المستخدمة | مفاتيح الصلاحية الظاهرة |
|---|---|---|---|---|---|
| FrmMonthLocks | أقفال الأشهر — الشهر المقفل لا يمكن الإضافة أو التعديل عليه في أي بيانات | [م] | `monthlocks` | MonthLockBLL | FrmMonthLocks.OnLockClick, FrmMonthLocks.OnUnlockClick, FrmMonthLocks.Reload, Schedule.Approve, Schedule.Unlock, System.MonthLock |
| FrmMonthlySchedule | الجدول الشهري للورديات | [م] | `monthly` | OrganizationBLL, PublicHolidayBLL, ScheduleBLL, SettingsBLL | FrmMonthlySchedule.LoadMonthData.Holidays, FrmMonthlySchedule.OnLoadClick, Schedule.Approve, Schedule.Edit, Schedule.Unlock |
| FrmRotationTemplates | قوالب أنظمة العمل الثابتة — تعريف قالب دوران (مثال: DEF:2,REST:1) وتطبيقه من الجدول الشهري | [م] | `rottemplates` | RotationTemplateBLL | Schedule.RotationManage |
| FrmRotationTemplateEdit | اسم القالب *: | [د] |  | RotationTemplateBLL | FrmRotationTemplateEdit.OnSaveClick |
| FrmMonthlySchedule\.Approval | خريطة التغطية اليومية —  | [ب] | `monthly` | ScheduleBLL, SettingsBLL, ShiftBLL | FrmMonthlySchedule.OnApproveFinalClick, FrmMonthlySchedule.OnCoverageClick, FrmMonthlySchedule.OnCsvClick, FrmMonthlySchedule.OnPrintClick, FrmMonthlySchedule.OnPrintClick.Status, FrmMonthlySchedule.OnRejectFinalClick … |
| FrmMonthlySchedule\.Editing |  | [ب] | `monthly` | ScheduleBLL | FrmMonthlySchedule.OnCopyDayClick, FrmMonthlySchedule.OnCopyPrevMonthClick, FrmMonthlySchedule.OnCopyRowClick, FrmMonthlySchedule.OnCopyWeekClick, FrmMonthlySchedule.OnFillClick, FrmMonthlySchedule.OnLockClick … |
| FrmMonthlySchedule\.Grid |  | [ب] | `monthly` | SettingsBLL, ShiftBLL | Sch.TargetMonthlyHours |
| FrmScheduleChanges | طلبات تعديل الورديات بعد اعتماد الجدول وقفله — شرط التوازن: مجموع الساعات الجديدة = القديم | [م] | `schedchanges` | EmployeeBLL, ScheduleBLL, ScheduleChangeBLL, ShiftBLL | FrmScheduleChanges.CreateDialog.LoadMonth, FrmScheduleChanges.CreateDialog.OnAddItemClick, FrmScheduleChanges.CreateDialog.OnOkClick, FrmScheduleChanges.CreateDialog.ResolveEmployee, FrmScheduleChanges.CreateDialog.UpdateBalance, FrmScheduleChanges.OnDecideClick … |
| FrmShiftEdit | كود الوردية *: | [د] |  | ShiftBLL | FrmShiftEdit.OnOkClick |
| FrmShifts | إدارة الورديات والقوالب | [م] | `shifts` | ShiftBLL | FrmShifts.OnAddClick, FrmShifts.OnDeleteClick, FrmShifts.OnEditClick, FrmShifts.OnToggleClick, FrmShifts.Reload, Org.Manage |

## الحضور والانصراف

| الشاشة | العنوان | الحالة | معرف القائمة | الأصناف BLL المستخدمة | مفاتيح الصلاحية الظاهرة |
|---|---|---|---|---|---|
| FrmAdjustmentEdit | الموظف *: | [د] |  | AttendanceAdjustmentBLL, EmployeeBLL | FrmAdjustmentEdit.LoadAdjustment, FrmAdjustmentEdit.OnSaveClick |
| FrmAdjustments | تصحيحات الحضور اليدوية — اعتماد يُطبق على سجل الحضور فعليًا | [م] | `adjustments` | AttendanceAdjustmentBLL | Attendance.ApproveAdjust, Attendance.Edit, FrmAdjustments.OnApproveClick, FrmAdjustments.OnRejectClick, FrmAdjustments.Reload |
| FrmAttendanceCalc | محرك حساب الحضور — إعادة احتساب الفترات من الجدول والبصمات | [م] | `attengine` | AttendanceBLL, OrganizationBLL | Attendance.Edit, Attendance.Engine, FrmAttendanceCalc.OnBrowseClick, FrmAttendanceCalc.OnRunClick |
| FrmAttendanceExceptions | سجل استثناءات الحضور — المحرك يعيد توليد أسطره عند إعادة الحساب، والأسطر اليدوية تبقى ثابتة | [م] | `attexceptions` | AttendanceExceptionBLL | Attendance.Edit, FrmAttendanceExceptions.OnDeleteClick, FrmAttendanceExceptions.Reload |
| FrmDeviceEdit | اسم الجهاز *: | [د] |  | DeviceBLL | FrmDeviceEdit.OnSaveClick |
| FrmDeviceUsers | المستخدمون المسجّلون في الجهاز (قراءة حيّة) | [د] |  | DeviceBLL, FingerprintBLL | FrmDeviceUsers.LoadUsers |
| FrmDevices | إدارة أجهزة البصمة وتنزيل السجلات | [م] | `devices` | DeviceBLL, FingerprintBLL | Devices.Manage, FrmDevices.BackgroundDiagnostics, FrmDevices.BackgroundDiagnosticsCompleted, FrmDevices.BackgroundDownload, FrmDevices.BackgroundDownloadCompleted, FrmDevices.OnAddClick … |
| FrmFingerprintImport | استيراد بصمات الحضور من ملفات Excel/CVL (CSV أو SpreadsheetML XML) | [م] | `fpimport` | FingerprintImportBLL | FrmFingerprintImport.ImportNew, FrmFingerprintImport.LoadColumnsAndGuess, FrmFingerprintImport.ParseAndPreview |
| FrmFingerprintLogs | سجل البصمات الخام كما وردت من الأجهزة | [م] | `fplogs` | DeviceBLL, FingerprintBLL | Fingerprint.ManualEntry, FrmFingerprintLogs.LoadFilterDefaults, FrmFingerprintLogs.OnManualEntryClick, FrmFingerprintLogs.Reload |
| FrmHolidayEdit | التاريخ (للعطلة السنوية يُستخدم الشهر واليوم فقط): | [د] |  | PublicHolidayBLL | FrmHolidayEdit.LoadHoliday, FrmHolidayEdit.OnSaveClick |
| FrmManualPunch | الموظف (رقم الموظف أو الاسم): | [د] |  | FingerprintBLL | FrmManualPunch.OnSaveClick |
| FrmPublicHolidays | العطل الرسمية — يقفزها محرك الحضور ولا تُحسب غيابًا | [م] | `holidays` | PublicHolidayBLL | Attendance.Edit, Attendance.Holidays, FrmPublicHolidays.OnDeleteClick, FrmPublicHolidays.Reload |

## الإجازات والأرصدة

| الشاشة | العنوان | الحالة | معرف القائمة | الأصناف BLL المستخدمة | مفاتيح الصلاحية الظاهرة |
|---|---|---|---|---|---|
| FrmBalanceEntry | إدخال أرصدة الإجازات الاعتيادية والعارضة — تتجدد مع بداية كل عام مالي، ويُدخلها موظف مختص لكل موظف أو مجموعة دفعة واحدة | [م] | `balanceentry` | EmployeeBLL, LeaveBLL, OrganizationBLL | FrmBalanceEntry.LoadEmployees, FrmBalanceEntry.OnSaveClick, Leaves.Approve, Leaves.Balances |
| FrmCarryForward | ترحيل الأرصدة — معاينة ثم تنفيذ موثق: كل حركة زوج قيدين (خروج/دخول) ذريّة ولا تتكرر أبدًا | [م] | `carryforward` | CarryForwardBLL, LeaveBLL, SettingsBLL | FrmCarryForward.LoadCaps, FrmCarryForward.LoadPreview, FrmCarryForward.OnCarryOverChanged, FrmCarryForward.OnRunClick, FrmCarryForward.OnSaveCapsClick, Leaves.Adjust |
| FrmFiscalYears | السنوات المالية — النوافذ محسوبة من إعداد بداية السنة (السياسات)، وكل سنة أرصدتها سجل مستقل لا يُعدَّل تاريخيًا | [م] | `fiscalyears` | LeaveBLL | FrmFiscalYears.LoadYears, FrmFiscalYears.OnBalancesClick, Leave.FiscalYearStart, Leaves.Balances |
| FrmLeaveBalances | الموظف: | [د] |  | EmployeeBLL, LeaveBLL | FrmLeaveBalances.LoadBalances, FrmLeaveBalances.OnSaveQuotaClick, FrmLeaveBalances.resolve, Leave.AllowCarryOver, Leave.BalanceTypes, Leaves.Approve … |
| FrmLeaveEdit | الموظف *: | [د] |  | LeaveBLL, LeaveConflictBLL | FrmLeaveEdit.LoadLeave, FrmLeaveEdit.LoadTypes, FrmLeaveEdit.OnSaveClick, FrmLeaveEdit.RefreshBalance |
| FrmLeaveLedger | نوع الإجازة: | [د] |  | LeaveBLL, LeaveWorkflowBLL | FrmLeaveLedger.Reload, FrmLeaveLedger.ctor |
| FrmLeavePermissionEdit | الموظف *: | [د] |  | LeavePermissionBLL | FrmLeavePermissionEdit.OnSaveClick |
| FrmLeavePermissions | الأذونات بالساعات — الحد الشهري ونمط الخصم من إعدادات النظام، وكل إذن يوثّق بنمطه وقت التسجيل | [م] | `leavepermissions` | LeavePermissionBLL | FrmLeavePermissions.OnApproveClick, FrmLeavePermissions.OnRejectClick, FrmLeavePermissions.Reload, Leaves.Approve, Leaves.Permissions |
| FrmLeavePolicies | سياسات الإجازات — التعديل يسري على الطلبات الجديدة فقط، وكل نسخة سياسة تُوثَّق بتاريخ سريانها | [م] | `leavepolicies` | LeaveBLL, SettingsBLL | FrmLeavePolicies.LoadPolicy, FrmLeavePolicies.LoadVersions, FrmLeavePolicies.OnSaveClick, FrmLeavePolicies.OnVersionClick, Leaves.Policy |
| FrmLeaveTypeEdit | الكود (حتى 10 حروف، فريد): | [د] |  | LeaveTypeBLL | FrmLeaveTypeEdit.LoadType, FrmLeaveTypeEdit.OnSaveClick |
| FrmLeaveTypes | أنواع الإجازات — الرصيد السنوي وخصائص التقديم | [م] | `leavetypes` | LeaveTypeBLL | FrmLeaveTypes.OnDeleteClick, FrmLeaveTypes.Reload, Org.Manage |
| FrmLeaves | إدارة الإجازات — طلبات، اعتماد، وأرصدة | [م] | `leaves` | LeaveBLL, LeaveWorkflowBLL | FrmLeaves.OnApproveClick, FrmLeaves.OnCancelPostClick, FrmLeaves.OnPostClick, FrmLeaves.OnRejectClick, FrmLeaves.Reload, Leave.Post … |
| FrmLongLeaveEdit | الموظف *: | [د] |  | LongLeaveBLL | FrmLongLeaveEdit.LoadLeave, FrmLongLeaveEdit.LoadTypes, FrmLongLeaveEdit.OnSaveClick |
| FrmLongLeaveTypeEdit | الكود (حتى 20 حرفًا، فريد): | [د] |  | LongLeaveTypeBLL | FrmLongLeaveTypeEdit.LoadType, FrmLongLeaveTypeEdit.OnSaveClick |
| FrmLongLeaveTypes | أنواع الإجازات طويلة المدة — حدها الشهري وحالتها | [م] | `longleavetypes` | LongLeaveTypeBLL | FrmLongLeaveTypes.OnDeleteClick, FrmLongLeaveTypes.Reload, Org.Manage |
| FrmLongLeaves | الإجازات طويلة المدة — كرعاية الطفل والأسرة والسفر والتحسين | [م] | `longleaves` | LongLeaveBLL | FrmLongLeaves.FrmEndDialog, FrmLongLeaves.LoadTypes, FrmLongLeaves.OnApproveClick, FrmLongLeaves.OnRejectClick, FrmLongLeaves.Reload, Leaves.Approve |
| FrmPartTime | فترات العمل بعض الوقت — كل فترة بنسبها المستقلة (وقت العمل / الأجر / استحقاق الاعتيادية / استحقاق العارضة) | [م] | `parttime` | LeaveBLL, PartTimeBLL | FrmPartTime.LoadPeriods, FrmPartTime.OnPreviewClick, Leaves.Approve, Leaves.PartTime |
| FrmPartTimeEdit | الموظف: | [د] |  | PartTimeBLL | FrmPartTimeEdit.OnSaveClick |
| FrmPolicyVersionEdit | رمز الإصدار: | [د] |  | — | Leaves.Policy |
| FrmSickCycles | الدورات المرضية — نافذة 360 يومًا من تاريخ أول عمل + شرائح كل طلب مُرحَّل | [م] | `sickcycles` | EmployeeBLL, LeavePolicy, SickCycleBLL | Leaves.Approve, Leaves.Balances |

## المعاملات والإضافي والجزاءات

| الشاشة | العنوان | الحالة | معرف القائمة | الأصناف BLL المستخدمة | مفاتيح الصلاحية الظاهرة |
|---|---|---|---|---|---|
| FrmMissionEdit | الموظف *: | [د] |  | MissionBLL | FrmMissionEdit.LoadMission, FrmMissionEdit.OnSaveClick |
| FrmMissions | إدارة المأموريات — اعتماد وإعفاء من حساب الحضور | [م] | `missions` | MissionBLL | FrmMissions.OnApproveClick, FrmMissions.OnRejectClick, FrmMissions.Reload, Missions.Approve |
| FrmOvertime | الساعات الإضافية — الاعتماد من حساب الحضور والمحرك | [م] | `overtime` | OvertimeBLL | Attendance.Edit, Attendance.Overtime, FrmOvertime.OnApproveClick, FrmOvertime.OnRejectClick, FrmOvertime.Reload, Overtime.Approve |
| FrmPenalties | إدارة الجزاءات — إنذار، خصم، جزاء، غياب، مخالفة | [م] | `penalties` | PenaltyBLL | FrmPenalties.OnDeleteClick, FrmPenalties.Reload, Penalties.Add, Penalties.Delete |
| FrmPenaltyEdit | الموظف *: | [د] |  | EmployeeBLL, PenaltyBLL | FrmPenaltyEdit.LoadPenalty, FrmPenaltyEdit.LoadTypes, FrmPenaltyEdit.OnSaveClick |

## التقارير والطباعة

| الشاشة | العنوان | الحالة | معرف القائمة | الأصناف BLL المستخدمة | مفاتيح الصلاحية الظاهرة |
|---|---|---|---|---|---|
| FrmPreviewHost | اختر النافذة ثم اضغط عرض: | [ب] |  | — | FrmPreviewHost.OnShowClick |
| FrmPrintSettings | \u0625\u0639\u062f\u0627\u062f\u0627\u062a \u0627\u0644\u0637\u0628\u0627\u0639\u0629 \u2014 \u062a\u0646\u0637\u0628\u0642 \u0639\u0644\u0649 \u062c\u0645\u064a\u0639 \u0627\u0644\u062a\u0642\u0627\u0631\u064a\u0631 \u0648\u0627\u0644\u0642\u0648\u0627\u0626\u0645 \u0627\u0644\u0645\u0637\u0628\u0648\u0639\u0629 | [م] | `printsettings` | SettingsBLL | FrmPrintSettings.OnSaveClick, Settings.Manage |
| FrmReports | التقارير — معاينة على الشاشة وتصدير إلى Excel وCSV (UTF-8 / RTL)، مُقسَّمة إلى 7 وحدات | [م] | `reports` | DeviceBLL, LeaveBLL, OrganizationBLL, CsvWriter | FrmReports.FilterDeviceId, FrmReports.OnExportCsvClick, FrmReports.RepopulateReports, FrmReports.LoadDepartments, FrmReports.OnExportClick, FrmReports.Reload, FrmReports.UpdateFilterItems, Settings.Manage … |

## المستخدمون والأمان

| الشاشة | العنوان | الحالة | معرف القائمة | الأصناف BLL المستخدمة | مفاتيح الصلاحية الظاهرة |
|---|---|---|---|---|---|
| FrmAuditLog | سجل العمليات (Audit Log) — آخر 1000 عملية | [م] | `audit` | AuditBLL | Audit.View, FrmAuditLog.Reload |
| FrmChangePassword | حفظ | [د] |  | UserBLL | FrmChangePassword.OnSaveClick |
| FrmLogin | Modern Time | [ب] |  | UserBLL | FrmLogin.OnLoginClick |
| FrmLoginHistory | سجل محاولات تسجيل الدخول — آخر 1000 محاولة | [م] | `logins` | UserBLL | Audit.View, FrmLoginHistory.LoadUsers, FrmLoginHistory.Reload |
| FrmPermissions | صلاحيات الأدوار + التجاوزات على مستوى المستخدم | [د] |  | UserBLL | FrmPermissions.ApplyRoleChanges, FrmPermissions.ApplyUserChanges, FrmPermissions.LoadCatalog, FrmPermissions.LoadRoleMatrix, FrmPermissions.LoadRoles, FrmPermissions.LoadUserOverrides … |
| FrmRoleEdit | اسم الدور *: | [د] |  | UserBLL | FrmRoleEdit.OnSaveClick |
| FrmRoles | أدوار المستخدمين — الأدوار الجديدة تُمنح صلاحياتها من شاشة الصلاحيات | [م] | `roles` | UserBLL | FrmRoles.OnDeleteClick, FrmRoles.Reload, Users.Manage |
| FrmUserEdit | اسم المستخدم: | [د] |  | OrganizationBLL, UserBLL | FrmUserEdit.LoadDepartments, FrmUserEdit.LoadRoles, FrmUserEdit.Save |
| FrmUsers | إدارة المستخدمين — أدوار، إيقاف/تفعيل، فتح الحساب، إعادة تعيين كلمة المرور | [م] | `users` | UserBLL | FrmUsers.OnResetPasswordClick, FrmUsers.OnToggleClick, FrmUsers.OnUnlockClick, FrmUsers.Reload, Roles.Manage, Users.Manage |

## إدارة النظام

| الشاشة | العنوان | الحالة | معرف القائمة | الأصناف BLL المستخدمة | مفاتيح الصلاحية الظاهرة |
|---|---|---|---|---|---|
| FrmBackupRestore | النسخ الاحتياطي لملف قاعدة البيانات (.mdb) — يدوي وتلقائي مع السجل والاستعادة | [م] | `backup` | BackupBLL | Backup.Execute, Backup.Restore, FrmBackupRestore.LoadFiles, FrmBackupRestore.LoadLog, FrmBackupRestore.OnBackupNowClick, FrmBackupRestore.OnCompactClick … |
| FrmDataCleanup | حذف سجلات العمليات التشغيلية القديمة (بصمات خام / عمليات / دخول) | [م] | `dbcleanup` | DatabaseBLL | FrmDataCleanup.LoadCounts, FrmDataCleanup.OnRunClick, Settings.Manage |
| FrmDataTransfer | أداة نقل البيانات من قاعدة Access إلى قاعدة PostgreSQL | [د] |  | DataTransferBLL | FrmDataTransfer.OnTransferClick |
| FrmDatabaseSettings | تغيير نوع قاعدة البيانات وإعدادات الاتصال | [د] |  | DatabaseSetupBLL | FrmDatabaseSettings.OnSaveClick |
| FrmDatabaseSetup | إعداد قاعدة البيانات (مرة واحدة قبل أول استخدام) | [د] |  | DatabaseSetupBLL | — |
| FrmDbInfo | معلومات ومراقبة قاعدة البيانات — قراءة فقط (لا تعديل هيكل من هذا القسم) | [م] | `dbinfo` | DatabaseBLL | FrmDbInfo.OnClearSlowClick, FrmDbInfo.OnTestClick, FrmDbInfo.Reload, Settings.Manage |
| FrmDbStructure | الأعمدة: | [د] |  | DatabaseBLL | FrmDbStructure.Reload |
| FrmDbTableData | أول  | [د] |  | DatabaseBLL | FrmDbTableData.ApplyFilter, FrmDbTableData.OnExportClick, FrmDbTableData.Reload |
| FrmDbTables | جداول النظام — الهيكل والبيانات (قراءة فقط، التعديل من نوافذ الإدارة المخصصة) | [م] | `dbtables` | DatabaseBLL | FrmDbTables.Reload, Settings.Manage |
| FrmDemoData | \u062a\u0648\u0644\u064a\u062f \u0628\u064a\u0627\u0646\u0627\u062a \u062a\u062c\u0631\u064a\u0628\u064a\u0629 \u0644\u0644\u0645\u0634\u0631\u0648\u0639 \u0643\u0627\u0645\u0644\u0627\u064b \u2014 \u0644\u0644\u062a\u062f\u0631\u064a\u0628 \u0648\u0627\u0644\u062a\u0642\u064a\u064a\u0645 \u0641\u0642\u0637 | [م] | `demo` | DemoDataBLL | FrmDemoData.OnGenerateClick (تأكيد مزدوج), Settings.Manage |
| FrmLicense | الترخيص والتفعيل — النظام يعمل بملف ترخيص موقَّع رقميًا من المطوّر | [م] | `license` | LicenseBLL | Settings.Manage |
| FrmSettingEdit | المفتاح (حتى 50 حرفًا): | [د] |  | — | — |
| FrmSettings | إعدادات النظام — جميع القواعد قابلة للتعديل من هنا | [م] | `settings` | SettingsBLL | FrmSettings.OnAddClick, FrmSettings.OnSaveClick, FrmSettings.Reload, Settings.Manage |

## غير مصنف

| الشاشة | العنوان | الحالة | معرف القائمة | الأصناف BLL المستخدمة | مفاتيح الصلاحية الظاهرة |
|---|---|---|---|---|---|
| FrmEarlyReturn | الموظف:  | [د] |  | EarlyReturnBLL | FrmEarlyReturn.OnSaveClick |
| FrmRejectReason | سبب الرفض (اختياري): | [د] |  | — | — |

## قدرات خلفية بلا واجهة أو نائمة (Backend without UI / Dormant)

| القدرة | الكلاس المسؤول | قاعدة البيانات | الحالة المُثبَتة بالأدلة | التوصية |
|---|---|---|---|---|
| سجلات دورات الإجازة المرضية | SickCycleBLL, SickCycleDAL, SickCycleCalculator | SickCycles, SickConsumptions | **حالة أخيرة:** محرك + تسجيل تلقائي عند الترحيل (8b3cf6f) + عكس عند إلغاء الترحيل (G3b — c21eb0a: SickConsumptions تُحذف بـ LeaveId بتدقيق Leave.SickConsumption.Reversed والفشل معزول، الديفتر لا يُلمس) + **شاشة عرض FrmSickCycles** (G3c — 8a5f8c9+c23cb83: عرض-فقط، NavItem `sickcycles` في «الأرصدة والسياسات» بمفاتيح {Leaves.Approve, Leaves.Balances} الموجودة، غلافا قراءة CyclesFor/ConsumptionsFor في BLL) | مكتملة — تسجيل وعكس وعرض |
| استوديو إصدار التراخيص | LicenseStudio (FrmIssueLicence, Signing, LicenceFile, CompanyStore, SubscriptionPlan) | ملفات ترخيص موقعة | مشروع مستقل بـ csproj خاص **خارج ModernTime.sln** — يبنيه CI ويرفقه في Release للوسوم؛ ليس جزءًا من تطبيق HR | لا تغيير — أداة مطوّر؛ موثقة في LICENSE_STUDIO.md |
| حزمة اختبارات المنطق | HR.Tests (20 ملفًا، 154 اختبارًا) | — | مشروع خارج ModernTime.sln، يُنفَّذ كخطوة CI إلزامية بعد البناء | لا تغيير |
| التنبيهات الجزئية | AlertsBLL.Collect | — | **مُنفَّذ (U1، كومِت `9a8a935` على `vibe/moderntime2-phase1-audit-5a98c5`):** Collect يغطي الآن 8 مصادر — الإجازات، المأموريات، الأجهزة الخاملة، طلبات تعديل الورديات، **+** الإضافي المعلَّق (`overtime`)، تصحيحات الحضور المعلَّقة (`adjustments`)، الأذونات بالساعات المعلَّقة (`leavepermissions`)، طلبات العودة المبكرة غير المعتمدة (`leaves`) — كلها قراءة فقط فوق BLL موجود، بلا قواعد عمل أو مفاتيح صلاحية جديدة | مُغلق — التفصيل في CHANGELOG_REFACTORING.md قسم U1 وFEATURE_UTILIZATION_AND_GAPS.md |
