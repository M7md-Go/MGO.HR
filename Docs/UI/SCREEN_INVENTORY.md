# SCREEN_INVENTORY — ModernTime UI (PHASE 01)

> **المصدر:** فحص آلي لكل ملفات `HR.UI/UI/*.cs` (100 ملف) عند كومِيت `9455e30` (v2.4.2) — معادلة الصعوبة موثقة أدناه. كل الأرقام من مسح فعلي، لا تقديرات.

> **التصنيف:** MDI = تُفتح داخل الهيكل عبر `FrmMain.OpenModule`/`ShowForm`؛ Dialog = تُفتح `ShowDialog` من فاتح موثق؛ Helper/Component = مكوّن غير نافذة مستقلة.

> تاريخ الفحص: 2026-12-19 — فرع `vibe/moderntime2-phase1-audit-5a98c5`.


## الملخص

| الصنف | العدد |
|---|---|
| MDI-Shell | 1 |
| MDI | 52 |
| Dialog | 32 |
| Startup | 2 |
| Helper/Component | 13 |
| **الإجمالي** | **100** |

## جدول الجرد (لكل ملف)

| الصنف | الشاشة/المكوّن | الملف | الأسطر | الوحدة (مجموعة القائمة) | فاتح الحوار | أدوات ثابتة L/S | TLP/FLP | Dock/Anchor | جداول | صعوبة | أولوية |
|---|---|---|---|---|---|---|---|---|---|---|---|
| MDI-Shell | FrmMain | `HR.UI/UI/FrmMain.cs` | 1087 | — | — | 1/0 | 0/0 | 3/0 | 0 | عالية | P1 |
| MDI | FrmAdjustments | `HR.UI/UI/FrmAdjustments.cs` | 378 | الحضور والانصراف. | — | 0/0 | 0/1 | 4/0 | 2 | متوسطة | P2 |
| MDI | FrmAlerts | `HR.UI/UI/FrmAlerts.cs` | 149 | الرئيسية. | — | 0/0 | 0/1 | 4/0 | 5 | متوسطة | P2 |
| MDI | FrmApprovals | `HR.UI/UI/FrmApprovals.cs` | 388 | الرئيسية. | — | 0/0 | 0/1 | 6/0 | 2 | متوسطة | P2 |
| MDI | FrmArchive | `HR.UI/UI/FrmArchive.cs` | 240 | شؤون العاملين. | — | 0/0 | 0/1 | 4/0 | 2 | منخفضة | P2 |
| MDI | FrmAttendanceCalc | `HR.UI/UI/FrmAttendanceCalc.cs` | 368 | الحضور والانصراف. | — | 0/0 | 0/2 | 5/0 | 2 | متوسطة | P1 |
| MDI | FrmAttendanceExceptions | `HR.UI/UI/FrmAttendanceExceptions.cs` | 345 | الحضور والانصراف. | — | 0/0 | 0/1 | 4/0 | 2 | منخفضة | P2 |
| MDI | FrmAuditLog | `HR.UI/UI/FrmAuditLog.cs` | 217 | إدارة النظام (users/security + settings + technical maintenance + session + info). | — | 0/0 | 0/1 | 4/0 | 2 | منخفضة | P2 |
| MDI | FrmBackupRestore | `HR.UI/UI/FrmBackupRestore.cs` | 357 | إدارة النظام (users/security + settings + technical maintenance + session + info). | — | 0/0 | 0/1 | 9/0 | 2 | منخفضة | P2 |
| MDI | FrmBalanceEntry | `HR.UI/UI/FrmBalanceEntry.cs` | 349 | الإجازات. | — | 0/0 | 0/1 | 4/0 | 3 | متوسطة | P2 |
| MDI | FrmCarryForward | `HR.UI/UI/FrmCarryForward.cs` | 355 | الإجازات. | — | 5/0 | 0/1 | 5/0 | 2 | متوسطة | P2 |
| MDI | FrmDashboard | `HR.UI/UI/FrmDashboard.cs` | 775 | الرئيسية. | — | 0/0 | 2/1 | 25/0 | 2 | متوسطة | P1 |
| MDI | FrmDataCleanup | `HR.UI/UI/FrmDataCleanup.cs` | 159 | إدارة النظام (users/security + settings + technical maintenance + session + info). | — | 8/8 | 0/0 | 0/0 | 0 | منخفضة | P2 |
| MDI | FrmDbInfo | `HR.UI/UI/FrmDbInfo.cs` | 264 | إدارة النظام (users/security + settings + technical maintenance + session + info). | — | 0/0 | 0/2 | 9/0 | 5 | متوسطة | P2 |
| MDI | FrmDbTables | `HR.UI/UI/FrmDbTables.cs` | 239 | إدارة النظام (users/security + settings + technical maintenance + session + info). | — | 0/0 | 0/1 | 4/0 | 4 | متوسطة | P2 |
| MDI | FrmDemoData | `HR.UI/UI/FrmDemoData.cs` | 174 | إدارة النظام (users/security + settings + technical maintenance + session + info). | — | 0/0 | 0/1 | 6/0 | 0 | منخفضة | P2 |
| MDI | FrmDevices | `HR.UI/UI/FrmDevices.cs` | 650 | الحضور والانصراف. | — | 0/0 | 0/1 | 4/0 | 2 | متوسطة | P2 |
| MDI | FrmEmployeeHistory | `HR.UI/UI/FrmEmployeeHistory.cs` | 195 | شؤون العاملين. | — | 0/0 | 0/1 | 4/0 | 2 | منخفضة | P2 |
| MDI | FrmEmployeeSchedule | `HR.UI/UI/FrmEmployeeSchedule.cs` | 375 | الجداول والدوام. | — | 0/0 | 0/1 | 5/0 | 5 | متوسطة | P2 |
| MDI | FrmEmployees | `HR.UI/UI/FrmEmployees.cs` | 665 | شؤون العاملين. | — | 0/0 | 0/1 | 4/0 | 1 | متوسطة | P1 |
| MDI | FrmFingerprintImport | `HR.UI/UI/FrmFingerprintImport.cs` | 411 | الحضور والانصراف. | — | 0/0 | 0/3 | 6/0 | 2 | متوسطة | P2 |
| MDI | FrmFingerprintLogs | `HR.UI/UI/FrmFingerprintLogs.cs` | 300 | الحضور والانصراف. | — | 0/0 | 0/1 | 4/0 | 2 | منخفضة | P2 |
| MDI | FrmFiscalYears | `HR.UI/UI/FrmFiscalYears.cs` | 186 | الإجازات. | — | 0/0 | 0/1 | 4/0 | 2 | منخفضة | P2 |
| MDI | FrmLeaveBalances | `HR.UI/UI/FrmLeaveBalances.cs` | 333 | الإجازات. | — | 16/15 | 0/0 | 0/0 | 2 | متوسطة | P2 |
| MDI | FrmLeavePermissions | `HR.UI/UI/FrmLeavePermissions.cs` | 358 | الإجازات. | — | 0/0 | 0/1 | 4/0 | 2 | منخفضة | P2 |
| MDI | FrmLeavePolicies | `HR.UI/UI/FrmLeavePolicies.cs` | 492 | الإجازات. | — | 7/0 | 0/1 | 7/0 | 2 | متوسطة | P2 |
| MDI | FrmLeaveTypes | `HR.UI/UI/FrmLeaveTypes.cs` | 236 | الإجازات. | — | 0/0 | 0/1 | 4/0 | 2 | منخفضة | P2 |
| MDI | FrmLeaves | `HR.UI/UI/FrmLeaves.cs` | 791 | الإجازات. | — | 0/0 | 0/1 | 4/0 | 2 | متوسطة | P1 |
| MDI | FrmLicense | `HR.UI/UI/FrmLicense.cs` | 271 | — | — | 0/0 | 1/1 | 8/0 | 0 | منخفضة | P2 |
| MDI | FrmLoginHistory | `HR.UI/UI/FrmLoginHistory.cs` | 173 | إدارة النظام (users/security + settings + technical maintenance + session + info). | — | 0/0 | 0/1 | 4/0 | 2 | منخفضة | P2 |
| MDI | FrmLongLeaveTypes | `HR.UI/UI/FrmLongLeaveTypes.cs` | 239 | الإجازات. | — | 0/0 | 0/1 | 4/0 | 2 | منخفضة | P2 |
| MDI | FrmLongLeaves | `HR.UI/UI/FrmLongLeaves.cs` | 515 | الإجازات. | — | 4/3 | 0/1 | 4/0 | 2 | متوسطة | P2 |
| MDI | FrmLookupManager | `HR.UI/UI/FrmLookupManager.cs` | 574 | شؤون العاملين. | — | 9/8 | 0/1 | 4/0 | 1 | متوسطة | P2 |
| MDI | FrmMissions | `HR.UI/UI/FrmMissions.cs` | 394 | المعاملات الإدارية (missions/penalties from الإجازات, overtime from الحضور). | — | 0/0 | 0/1 | 4/0 | 2 | متوسطة | P2 |
| MDI | FrmModuleHome | `HR.UI/UI/FrmModuleHome.cs` | 185 | شؤون العاملين. | — | 0/0 | 0/3 | 3/0 | 0 | منخفضة | P2 |
| MDI | FrmMonthLocks | `HR.UI/UI/FrmMonthLocks.cs` | 278 | الجداول والدوام. | — | 0/0 | 0/1 | 4/0 | 2 | منخفضة | P2 |
| MDI | FrmMonthlySchedule | `HR.UI/UI/FrmMonthlySchedule.Approval.cs` | 277 | الجداول والدوام. | — | 0/0 | 0/0 | 1/0 | 1 | منخفضة | P1 |
| MDI | FrmMonthlySchedule | `HR.UI/UI/FrmMonthlySchedule.Editing.cs` | 535 | الجداول والدوام. | — | 0/0 | 0/0 | 0/0 | 0 | منخفضة | P1 |
| MDI | FrmMonthlySchedule | `HR.UI/UI/FrmMonthlySchedule.Grid.cs` | 257 | الجداول والدوام. | — | 0/0 | 0/0 | 0/0 | 4 | متوسطة | P1 |
| MDI | FrmMonthlySchedule | `HR.UI/UI/FrmMonthlySchedule.cs` | 587 | الجداول والدوام. | — | 0/0 | 0/1 | 4/0 | 1 | متوسطة | P1 |
| MDI | FrmOvertime | `HR.UI/UI/FrmOvertime.cs` | 307 | المعاملات الإدارية (missions/penalties from الإجازات, overtime from الحضور). | — | 0/0 | 0/1 | 4/0 | 2 | منخفضة | P2 |
| MDI | FrmPartTime | `HR.UI/UI/FrmPartTime.cs` | 331 | الإجازات. | — | 0/0 | 0/1 | 4/0 | 2 | منخفضة | P2 |
| MDI | FrmPenalties | `HR.UI/UI/FrmPenalties.cs` | 297 | المعاملات الإدارية (missions/penalties from الإجازات, overtime from الحضور). | — | 0/0 | 0/1 | 4/0 | 2 | منخفضة | P2 |
| MDI | FrmPrintSettings | `HR.UI/UI/FrmPrintSettings.cs` | 484 | إدارة النظام (users/security + settings + technical maintenance + session + info). | — | 0/0 | 3/3 | 16/0 | 1 | متوسطة | P2 |
| MDI | FrmPublicHolidays | `HR.UI/UI/FrmPublicHolidays.cs` | 277 | الحضور والانصراف. | — | 0/0 | 0/1 | 4/0 | 2 | منخفضة | P2 |
| MDI | FrmReports | `HR.UI/UI/FrmReports.cs` | 884 | التقارير. | — | 0/0 | 0/1 | 4/0 | 3 | عالية | P1 |
| MDI | FrmRoles | `HR.UI/UI/FrmRoles.cs` | 209 | إدارة النظام (users/security + settings + technical maintenance + session + info). | — | 0/0 | 0/1 | 4/0 | 2 | منخفضة | P2 |
| MDI | FrmRotationTemplates | `HR.UI/UI/FrmRotationTemplates.cs` | 239 | الجداول والدوام. | — | 0/0 | 0/1 | 4/0 | 2 | منخفضة | P2 |
| MDI | FrmScheduleChanges | `HR.UI/UI/FrmScheduleChanges.cs` | 774 | الجداول والدوام. | — | 0/0 | 0/2 | 8/0 | 6 | عالية | P1 |
| MDI | FrmSettings | `HR.UI/UI/FrmSettings.cs` | 339 | إدارة النظام (users/security + settings + technical maintenance + session + info). | — | 0/0 | 0/1 | 5/0 | 5 | متوسطة | P2 |
| MDI | FrmShifts | `HR.UI/UI/FrmShifts.cs` | 364 | الجداول والدوام. | — | 0/0 | 0/1 | 4/0 | 1 | منخفضة | P2 |
| MDI | FrmSickCycles | `HR.UI/UI/FrmSickCycles.cs` | 272 | الإجازات. | — | 0/0 | 0/1 | 8/0 | 2 | منخفضة | P2 |
| MDI | FrmUsers | `HR.UI/UI/FrmUsers.cs` | 368 | إدارة النظام (users/security + settings + technical maintenance + session + info). | — | 4/0 | 0/1 | 4/0 | 2 | متوسطة | P2 |
| Dialog | FrmAbout | `HR.UI/UI/FrmAbout.cs` | 124 | FrmMain.cs |  | 0/0 | 0/0 | 5/0 | 0 | منخفضة | P3 |
| Dialog | FrmAdjustmentEdit | `HR.UI/UI/FrmAdjustmentEdit.cs` | 340 | FrmAdjustments.cs |  | 19/19 | 0/0 | 0/0 | 0 | متوسطة | P3 |
| Dialog | FrmChangePassword | `HR.UI/UI/FrmChangePassword.cs` | 113 | FrmLogin.cs, FrmMain.cs |  | 3/3 | 0/0 | 0/0 | 0 | منخفضة | P3 |
| Dialog | FrmDataTransfer | `HR.UI/UI/FrmDataTransfer.cs` | 169 | FrmMain.cs |  | 7/7 | 0/0 | 2/5 | 0 | منخفضة | P3 |
| Dialog | FrmDatabaseSettings | `HR.UI/UI/FrmDatabaseSettings.cs` | 156 | FrmMain.cs |  | 6/5 | 0/0 | 2/0 | 0 | منخفضة | P3 |
| Dialog | FrmDbStructure | `HR.UI/UI/FrmDbStructure.cs` | 171 | FrmDbTables.cs |  | 8/4 | 0/0 | 0/3 | 3 | متوسطة | P3 |
| Dialog | FrmDbTableData | `HR.UI/UI/FrmDbTableData.cs` | 218 | FrmDbTables.cs |  | 0/0 | 0/1 | 4/0 | 1 | منخفضة | P3 |
| Dialog | FrmDeviceEdit | `HR.UI/UI/FrmDeviceEdit.cs` | 202 | FrmDevices.cs |  | 14/12 | 0/0 | 0/0 | 0 | متوسطة | P3 |
| Dialog | FrmDeviceUsers | `HR.UI/UI/FrmDeviceUsers.cs` | 185 | FrmDevices.cs |  | 0/0 | 0/1 | 4/0 | 2 | منخفضة | P3 |
| Dialog | FrmEarlyReturn | `HR.UI/UI/FrmEarlyReturn.cs` | 168 | FrmLeaves.cs |  | 10/10 | 0/0 | 0/0 | 0 | منخفضة | P3 |
| Dialog | FrmEmployeeEdit | `HR.UI/UI/FrmEmployeeEdit.cs` | 874 | FrmEmployeeFile.cs, FrmEmployees.cs |  | 12/12 | 0/0 | 1/0 | 0 | عالية | P1 |
| Dialog | FrmEmployeeFile | `HR.UI/UI/FrmEmployeeFile.cs` | 1475 | FrmEmployees.cs |  | 0/0 | 4/5 | 28/0 | 2 | عالية | P1 |
| Dialog | FrmEmployeeFiles | `HR.UI/UI/FrmEmployeeFiles.cs` | 273 | FrmEmployeeFile.cs, FrmEmployees.cs |  | 0/0 | 0/1 | 4/0 | 6 | متوسطة | P3 |
| Dialog | FrmHolidayEdit | `HR.UI/UI/FrmHolidayEdit.cs` | 139 | FrmPublicHolidays.cs |  | 7/1 | 0/0 | 0/0 | 0 | منخفضة | P3 |
| Dialog | FrmLeaveEdit | `HR.UI/UI/FrmLeaveEdit.cs` | 341 | FrmLeaves.cs |  | 15/15 | 0/0 | 0/0 | 0 | متوسطة | P1 |
| Dialog | FrmLeaveLedger | `HR.UI/UI/FrmLeaveLedger.cs` | 284 | FrmLeaves.cs |  | 0/0 | 0/1 | 4/0 | 2 | منخفضة | P3 |
| Dialog | FrmLeavePermissionEdit | `HR.UI/UI/FrmLeavePermissionEdit.cs` | 168 | FrmLeavePermissions.cs |  | 12/12 | 0/0 | 0/0 | 0 | منخفضة | P3 |
| Dialog | FrmLeaveTypeEdit | `HR.UI/UI/FrmLeaveTypeEdit.cs` | 180 | FrmLeaveTypes.cs |  | 10/3 | 0/0 | 0/0 | 0 | منخفضة | P3 |
| Dialog | FrmLongLeaveEdit | `HR.UI/UI/FrmLongLeaveEdit.cs` | 349 | FrmLongLeaves.cs |  | 17/17 | 0/0 | 0/0 | 0 | متوسطة | P3 |
| Dialog | FrmLongLeaveTypeEdit | `HR.UI/UI/FrmLongLeaveTypeEdit.cs` | 203 | FrmLongLeaveTypes.cs |  | 12/4 | 0/0 | 0/0 | 0 | منخفضة | P3 |
| Dialog | FrmManualPunch | `HR.UI/UI/FrmManualPunch.cs` | 162 | FrmFingerprintLogs.cs |  | 13/2 | 0/0 | 0/0 | 0 | منخفضة | P3 |
| Dialog | FrmMissionEdit | `HR.UI/UI/FrmMissionEdit.cs` | 287 | FrmMissions.cs |  | 21/19 | 0/0 | 0/0 | 0 | متوسطة | P3 |
| Dialog | FrmPartTimeEdit | `HR.UI/UI/FrmPartTimeEdit.cs` | 270 | FrmPartTime.cs |  | 15/15 | 0/0 | 0/0 | 0 | متوسطة | P3 |
| Dialog | FrmPenaltyEdit | `HR.UI/UI/FrmPenaltyEdit.cs` | 293 | FrmPenalties.cs |  | 15/15 | 0/0 | 0/0 | 0 | متوسطة | P3 |
| Dialog | FrmPermissions | `HR.UI/UI/FrmPermissions.cs` | 485 | FrmRoles.cs |  | 0/0 | 0/2 | 8/0 | 5 | متوسطة | P3 |
| Dialog | FrmPolicyVersionEdit | `HR.UI/UI/FrmPolicyVersionEdit.cs` | 127 | FrmLeavePolicies.cs |  | 8/1 | 0/0 | 0/0 | 0 | منخفضة | P3 |
| Dialog | FrmRejectReason | `HR.UI/UI/FrmRejectReason.cs` | 63 | FrmLeaves.cs |  | 4/1 | 0/0 | 0/0 | 0 | منخفضة | P3 |
| Dialog | FrmRoleEdit | `HR.UI/UI/FrmRoleEdit.cs` | 94 | FrmRoles.cs |  | 4/4 | 0/0 | 0/0 | 0 | منخفضة | P3 |
| Dialog | FrmRotationTemplateEdit | `HR.UI/UI/FrmRotationTemplateEdit.cs` | 227 | FrmRotationTemplates.cs |  | 10/3 | 0/0 | 0/0 | 3 | متوسطة | P3 |
| Dialog | FrmSettingEdit | `HR.UI/UI/FrmSettingEdit.cs` | 107 | FrmSettings.cs |  | 8/3 | 0/0 | 0/0 | 0 | منخفضة | P3 |
| Dialog | FrmShiftEdit | `HR.UI/UI/FrmShiftEdit.cs` | 382 | FrmShifts.cs |  | 19/17 | 0/0 | 0/0 | 0 | متوسطة | P3 |
| Dialog | FrmUserEdit | `HR.UI/UI/FrmUserEdit.cs` | 258 | FrmUsers.cs |  | 14/8 | 0/0 | 0/0 | 0 | متوسطة | P3 |
| Helper | BarChartPanel | `HR.UI/UI/BarChartPanel.cs` | 164 | — | — | 0/0 | 0/0 | 0/0 | 0 | منخفضة | P3 |
| Helper | DatabaseSetupPanel | `HR.UI/UI/DatabaseSetupPanel.cs` | 252 | — | — | 12/11 | 0/0 | 0/0 | 0 | متوسطة | P3 |
| Helper | EmployeeResolve | `HR.UI/UI/EmployeeResolve.cs` | 99 | — | — | 0/0 | 0/0 | 0/0 | 0 | منخفضة | P3 |
| Helper | FrmAlertToast | `HR.UI/UI/FrmAlertToast.cs` | 74 | — | — | 0/0 | 0/0 | 1/0 | 0 | منخفضة | P3 |
| Helper | FrmDatabaseSetup | `HR.UI/UI/FrmDatabaseSetup.cs` | 180 | — | — | 6/5 | 0/0 | 2/0 | 0 | منخفضة | P3 |
| Startup | FrmLogin | `HR.UI/UI/FrmLogin.cs` | 132 | — | — | 6/6 | 0/0 | 2/0 | 0 | منخفضة | P3 |
| Helper | FrmPreviewHost | `HR.UI/UI/FrmPreviewHost.cs` | 197 | — | — | 4/4 | 0/0 | 0/0 | 0 | منخفضة | P3 |
| Startup | FrmSplash | `HR.UI/UI/FrmSplash.cs` | 214 | — | — | 0/0 | 0/0 | 9/0 | 0 | منخفضة | P3 |
| Helper | GridPrintHelper | `HR.UI/UI/GridPrintHelper.cs` | 445 | — | — | 0/0 | 0/0 | 0/0 | 0 | منخفضة | P3 |
| Helper | ListScreens | `HR.UI/UI/ListScreens.cs` | 58 | — | — | 0/0 | 0/0 | 1/0 | 0 | منخفضة | P3 |
| Helper | MenuIcons | `HR.UI/UI/MenuIcons.cs` | 525 | — | — | 0/0 | 0/0 | 0/0 | 0 | منخفضة | P3 |
| Helper | PrintProfile | `HR.UI/UI/PrintOptions.cs` | 167 | — | — | 0/0 | 0/0 | 0/0 | 0 | منخفضة | P3 |
| Helper | ReasonDialog | `HR.UI/UI/ReasonDialog.cs` | 97 | — | — | 4/4 | 0/0 | 0/0 | 0 | منخفضة | P3 |
| Helper | Theme | `HR.UI/UI/Theme.cs` | 456 | — | — | 0/1 | 0/0 | 3/0 | 0 | منخفضة | P3 |
| Helper | UserNames | `HR.UI/UI/UserNames.cs` | 45 | — | — | 0/0 | 0/0 | 0/0 | 0 | منخفضة | P3 |

## معادلة الصعوبة (استدلالية موثقة)

النقاط = الأسطر÷200 + (Location+Size)÷12 + الجداول×0.6 + عدد TabControls — عالية ≥ 6، متوسطة ≥ 3، وإلا منخفضة. الأولوية: P1 للشاشات الجوهرية التشغيلية (المسرد أعلاه)، P2 لكل MDI، P3 للحوارات والمساعدات.

## ملاحظات جردية مثبتة

- **صفر** ملفات `.Designer.cs` و**صفر** `.resx` — كل الواجهة تُبنى برمجيًا (يعني إعادة التخطيط تعديل C# حرفي، بلا مصمم فيجوال ستوديو).
- `FrmEmployeeFile` (1475L) و`FrmMain` (1087L) و`FrmReports` (884L) الأثقل — مُقسَّم جزئيًا partial (`FrmMonthlySchedule` على 4 أجزاء).
- 12 ملفًا بلا `Theme.Apply` أصلًا: كلها مساعدات/مكونات غير نوافذ (Theme, MenuIcons, ListScreens, BarChartPanel, DatabaseSetupPanel, GridPrintHelper, EmployeeResolve, UserNames, PrintProfile, ReasonDialog, FrmAlertToast, أجزاء FrmMonthlySchedule partial) — طبيعي لأنها لا تمتلك Form خاصًا بها إلا toast/preview.