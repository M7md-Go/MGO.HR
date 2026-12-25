# V251_PROJECT_STRUCTURE — البنية الفعلية للمشروع (Phase 00)

مسح فعلي للسورس في Commit `580a80b`. الأرقام تعدادات ملفات حقيقية.

## 1. شجرة الحل

```
ModernTime.sln (Visual Studio 2012, 6 projects, Debug/Release x86)
├── HR.Entities/   class library — .NET 4.0 Client — 67 ملف .cs (50 Entity)
├── HR.Helpers/    class library — .NET 4.0 Client — 7 ملفات .cs
├── HR.DAL/        class library — .NET 4.0 Client — 29 ملف .cs (Access OLEDB)
├── HR.BLL/        class library — .NET 4.0 Client — 31 ملف .cs
├── HR.Services/   class library — .NET 4.0 Client — 6 ملفات .cs
│                  (AttendanceEngine, ReportEngine, DashboardEngine, ExcelWriter, ZkGateway)
└── HR.UI/         WinExe — .NET 4.0 Client — x86 — AssemblyName: ModernTime — 70 ملف .cs
                   (63 نموذج Frm*, Theme.cs, Program.cs, App.config)
```

**إجمالي:** 210 ملف `.cs`. لا مشاريع أخرى. **لا `HR.Tests`، لا `HR.Reports`، لا `Installer`.**

## 2. روابط الاعتماد

```
HR.UI → HR.BLL → HR.DAL → HR.Entities
  │          │         │
  └──────── HR.Helpers ◄─┴── HR.Services (يستخدم Entities/Helpers)
```
- HR.UI أيضًا reference إلى COM: `ADOX` (لإنشاء قاعدة Access).
- لا حزم NuGet، لا EF/ORM. اتصال Access عبر `System.Data.OleDb` مع `Microsoft.Jet.OLEDB.4.0`.

## 3. ملفات البنية الحرجة

| الملف | الدور |
|---|---|
| `HR.Helpers/AppContext.cs` | سياق التطبيق: المستخدم الحالي، الصلاحيات، مسارات البيانات/القاعدة/السجلات |
| `HR.Helpers/PasswordHasher.cs` | هاش كلمات المرور: **SHA-256 بملح + مقارنة ثابتة الزمن** |
| `HR.Helpers/Logger.cs` | تسجيل الأخطار إلى `DataFolder/Logs` |
| `HR.Helpers/Theme.cs` | الثيم الموحّد للواجهات (الملف الوحيد من نوعه؛ **لا `UiComponents.cs`**) |
| `HR.DAL/Db.cs` | نقطة الوصول المركزية لـ Access، كل SQL معلّم (parameterized) |
| `HR.DAL/DbInitializer.cs` / `DbSchema.cs` | إنشاء القاعدة من `ModernTime_Schema.sql` |
| `HR.DAL/BackupDAL.cs` + `HR.BLL/BackupBLL.cs` | النسخ الاحتياطي والاستعادة (نسخ ملف MDB) |
| `HR.Services/AttendanceEngine.cs` | محرك الحضور (حالات TEST_SCENARIOS 1–12) |
| `HR.UI/Program.cs` | نقطة الدخول: تهيئة، شاشة بداية، حلقة تسجيل دخول، معالج أخطار مركزي |
| `HR.UI/UI/FrmPreviewHost.cs` | معرض معاينة الشاشات — **DEBUG فقط** (`/preview`) |
| `HR.UI/UI/FrmAbout.cs` | يعرض إصدار التجميع فعليًا (`1.1.0`) |
| `HR.UI/App.config` | `supportedRuntime v4.0 Client`؛ `DatabasePath`/`SchemaPath` فارغان (مسارات افتراضية) |

## 4. جرد الشاشات (63 نموذجًا — الجرد المفصل في Phase 05)

الفئات الرئيسية (استخراج أولي، الجرد المفصل في Phase 05):

- **الهوية والأمان:** `FrmLogin`, `FrmChangePassword`, `FrmPermissions`, `FrmRoles`, `FrmRoleEdit`, `FrmLoginHistory`, `FrmAuditLog`
- **الموظفون والتنظيم:** `FrmEmployees`, `FrmEmployeeEdit`, `FrmEmployeeFiles`, `FrmEmployeeHistory`, `FrmEmployeeSchedule`
- **الحضور والبصمة:** `FrmAttendanceCalc`, `FrmAttendanceExceptions`, `FrmFingerprintLogs`, `FrmDevices`, `FrmDeviceEdit`, `FrmDeviceUsers`
- **الورديات والجدولة:** `FrmShifts`, `FrmShiftEdit`, `FrmMonthlySchedule`, `FrmScheduleChanges`, `FrmOvertime`, `FrmHolidays`/`FrmPublicHolidays`, `FrmHolidayEdit`
- **الإجازات:** `FrmLeaves`, `FrmLeaveEdit`, `FrmLeaveTypes`, `FrmLeaveTypeEdit`, `FrmLeaveBalances`, `FrmLongLeaves`, `FrmLongLeaveEdit`, `FrmLongLeaveTypes`, `FrmLongLeaveTypeEdit`, `FrmBalanceEntry`
- **المهام والجزاءات:** `FrmMissions`, `FrmMissionEdit`, `FrmPenalties`, `FrmPenaltyEdit`, `FrmAdjustments`, `FrmAdjustmentEdit`
- **الإدارة والتقارير:** `FrmMain`, `FrmDashboard`, `FrmReports`, `FrmSettings`, `FrmSettingEdit`, `FrmBackupRestore`, `FrmArchive`, `FrmAlerts`, `FrmDbInfo`, `FrmDbTables`, `FrmDbTableData`, `FrmDbStructure`, `FrmDataCleanup`, `FrmDemoData`, `FrmLookupManager`, `FrmPrintSettings`, `FrmPreviewHost` (DEBUG), `FrmAbout`, `FrmSplash`, `FrmRejectReason`

## 5. قواعد البيانات والملفات non-code

| الملف | الوصف |
|---|---|
| `Database/ModernTime_Schema.sql` | 42 جدول Access DDL + فهارس وقيود |
| `.github/workflows/build.yml` | CI: بناء Release x86 على Windows، Artifact `ModernTime.zip`، Release عند Tags `v*` — **بدون خطوة اختبار** |
| `Docs/` | 15 وثيقة: PHASE1_DESIGN، PHASE2–13 STATUS، TEST_SCENARIOS + تقارير V251 الأربعة هذه |
| `README.md` | وصف البنية والمتطلبات (يذكر .NET 4.0/VS2012 — مطابق للسورس) |

## 6. ملفات مذكورة في المهمة وغير موجودة فعليًا

`HR.Tests/` · `HR.Tests/VisualTestRunner.cs` · `Installer/ModernTimeSetup.iss` · `DatabaseSetup.xml` · `UiComponents.cs` · أي كود PostgreSQL/Npgsql · أي استخدام DPAPI · أي استخدام ProgramData · `app.manifest`.
