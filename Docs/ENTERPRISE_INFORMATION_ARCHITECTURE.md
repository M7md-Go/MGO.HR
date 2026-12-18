# ENTERPRISE_INFORMATION_ARCHITECTURE.md — معمارية المعلومات المؤسسية (تصميم)

**الحالة:** وثيقة تصميم (Blueprint) — لا تعديل كود في هذه المرحلة. حُدثت من الأدلة الفعلية: `BuildMenu` في `HR.UI/UI/FrmMain.cs` (المجموعات الثماني المُنفَّذة، Ctrl+1..8، F5/F6/F7)، `NAVIGATION_MAP.md` (ENT2b/ENT3 المُنفَّذ)، `FORM_FUNCTION_MATRIX.md` (86 شاشة Frm*، صفر SQL في الواجهة، 39/~40 كلاس BLL مستخدمة)، `ENTERPRISE_FEATURE_INVENTORY.md`، و`FEATURE_UTILIZATION_AND_GAPS.md` بحالاتها بعد قرارات المالك (M1 مؤجَّلة، G3 مُفعَّلة 8b3cf6f، G4 إبقاء كامل).

**قاعدة الحماية (محرَّسة):** إخفاء عنصر قائمة ليس حماية — كل NavItem بوابة `HasAnyPermission` على العرض فقط، والحماية الحقيقية `RequireAnyPermission`/`AppContext.HasPermission` في BLL. لا تغيير في أي مفتاح صلاحية في هذا التصميم.

---

## 1) الوحدات المكتشفة (كما يدعمها النظام فعليًا — لا وحدات مُخترَعة)

القائمة الاسترشادية للبرومبت (11 وحدة) تقابلها في النظام **9 وحدات فعلية** + 2 تجميعة نظامية، كلها مُنفَّذة كمجموعات FrmMain الثماني:

| وحدة البرومبت | الوحدة الفعلية في MGO.HR | الدليل |
|---|---|---|
| Dashboard | مجموعة «ملف»: لوحة التحكم + مركز التنبيهات (F5/F7) | NavItems `dashboard`/`alerts` |
| Employee Management | مجموعة «الموظفين» + سجل التاريخ + الأرشيف | `employees`/`emphistory`/`archive` |
| Organization Management | الهيكل التنظيمي + الورديات + أنواع الإجازات (LookupManager) | `org`/`shifts`/`leavetypes`/`longleavetypes` |
| Workforce & Scheduling | مجموعة «الجداول الشهرية» كاملة | `monthly`/`empschedule`/`schedchanges`/`monthlocks`/`rottemplates` |
| Attendance Management | مجموعة «الحضور» كاملة | `attengine`/`adjustments`/`attexceptions`/`holidays`/`devices`/`fplogs`/`fpimport` |
| Leave Management | مجموعة «الإجازات» كاملة | 12 NavItem (طلبات/طويلة/أذونات/أرصدة/سياسات/ترحيل/سنوات) |
| Missions & Permissions | مجموعة «الحركات»: المأموريات/الجزاءات/الإضافي | `missions`/`penalties`/`overtime` |
| Penalties & Overtime | (مدمجة في الحركات أعلاه — مبرَّر: نفس دورة الإدخال/الاعتماد) | — |
| Reports & Analytics | مجموعة «التقارير» | `reports` (FrmReports) |
| Users & Security | مجموعة «ملف»: المستخدمون/الأدوار/سجلا الدخول والعمليات | `users`/`roles`/`logins`/`audit` |
| System Administration | مجموعة «إدارة قاعدة البيانات» + الإعدادات | `settings`/`printsettings`/`backup`/`dbinfo`/`dbtables`/`dbcleanup`/`demo`/`license` |

**الخلاصة:** لا تُنشأ وحدة جديدة بلا دليل — التصميم يعيد تنظيم ما هو موجود فقط.

## 2) الشجرة المستهدفة (نفس المجموعات الثماني المُنفَّذة + تغييرات مُبرَّرة فقط)

```
الرئيسية (Ctrl+1)                     [الجميع]
├─ لوحة التحكم (F5)        dashboard   FrmDashboard
├─ مركز التنبيهات (F7)     alerts      FrmAlerts          [U1: 8 مسارات اعتماد + G1: toast]
├─ التقارير                reports     FrmReports         [ترقية مقترحة §4]
├─ المستخدمون              users       FrmUsers           [Users.Manage]
├─ الأدوار                 roles       FrmRoles           [Users.Manage/Roles.Manage]
├─ سجل الدخول / العمليات   logins/audit                   [Audit.View]
├─ الإعدادات               settings    FrmSettings        [M2 مُنفَّذ: تبويبات حسب الوحدة]
└─ النسخ الاحتياطي         backup      FrmBackupRestore

الموظفون (Ctrl+2)                     [Employees.*]
├─ إدارة الموظفين          employees   FrmEmployees → FrmEmployeeFile (ENT4b: 11 تبويبًا)
├─ سجل تاريخ الموظف        emphistory  FrmEmployeeHistory
├─ أرشيف الموظفين          archive     FrmArchive
└─ الهيكل + الورديات       org/shifts  FrmLookupManager/FrmShifts [Org.Manage]

الجداول الشهرية (Ctrl+3)              [Schedule.*]
├─ الجدول الشهري (F6)      monthly     FrmMonthlySchedule [M1: التغطية/CSV تبقى هنا — مؤجَّلة]
├─ جدول موظف / طلبات تعديل empschedule/schedchanges
├─ أقفال الأشهر            monthlocks  FrmMonthLocks
└─ قوالب دوران العمل       rottemplates FrmRotationTemplates [Schedule.RotationManage]

الحضور (Ctrl+4)                       [Attendance.*]
├─ محرك الحضور             attengine   FrmAttendanceCalc
├─ تصحيحات / استثناءات     adjustments/attexceptions
├─ أجهزة + سجلات + استيراد devices/fplogs/fpimport
└─ العطل الرسمية           holidays    FrmPublicHolidays

الإجازات (Ctrl+5)                     [Leaves.*/Leave.*]
├─ الطلبات (قرارات فقط)    leaves      FrmLeaves          [M3 مُنفَّذ]
├─ أرصدة الإجازات          leavebalances FrmLeaveBalances [M3 مُنفَّذ: عنصر قائمة مستقل]
├─ الطويلة/الأذونات/بعض الوقت longleaves/leavepermissions/parttime
├─ إدخال الأرصدة/الترحيل/السنوات balanceentry/carryforward/fiscalyears
└─ الأنواع والسياسات       leavetypes/longleavetypes/leavepolicies

الحركات (Ctrl+6)                      [Missions.*/Penalties.*/Overtime.*]
├─ المأموريات / الجزاءات / الإضافي missions/penalties/overtime
└─ (الإضافي يظهر الآن في مركز التنبيهات [U1])

التقارير (Ctrl+7)                     [Reports.View]
└─ مركز التقارير           reports     FrmReports         [خريطة §4]

إدارة قاعدة البيانات (Ctrl+8)         [Settings.Manage/Database.*]
├─ معلومات/جداول/تنظيف/ترخيص dbinfo/dbtables/dbcleanup/license
└─ بيانات تجريبية          demo        FrmDemoData [Settings.Manage]
```

## 3) التكرارات والخلطات المتبقية (بعد M2/M3 المُنفَّذتين)

| # | الموضع | المشكلة | التصميم المقترح | الحالة |
|---|---|---|---|---|
| IA-1 | مجموعة «ملف» | 11 عنصرًا تخدم أدوارًا مختلفة (تنبيهات + أمان + نسخ + أقفال) | **مُنفَّذة سلفًا — تحقق كومِت 60e8daa (ENT3):** «أقفال الأشهر» انتقلت من «ملف» إلى مجموعة الجداول وفق جدول الترحيل المعتمد، والأمان والنسخ إلى إدارة النظام؛ التحقق على HEAD: NavItem `monthlocks` واحد داخل miSchedule | مُنفَّذة |
| IA-2 | الورديات في مجموعتين | `shifts` تحت الموظفين، جدولتها تحت الجداول الشهرية | مقبول موثقًا (الوردية = كيان تنظيمي وجدولتها = تشغيل) — لا نقل | قرار إبقاء |
| IA-3 | مركز التقارير وحيدًا | كل التقارير عبر FrmReports بلا تصنيف وحدات | تصفية أولية «الوحدة:» (سبع وحدات، إعادة توزيع عرض فقط) | **مُنفَّذ** (مرحلة 3 — 974a1d7) |
| IA-4 | أنواع الإجازات | **تصحيح الفرضية بالتحقق:** لا ازدواجية مداخل — NavItem `leavetypes` واحد في مجموعة الإجازات («التعريفات») في كل النسخ (master وHEAD)؛ الخلط الفعلي هو مفتاح `Org.Manage` على مدخل داخل مجموعة الإجازات | لا نقل مطلوب؛ المفتاح يبقى كما هو (تغيير المفاتيح = قواعد عمل غير موافق عليها) — الحماية في BLL كما هي | محسومة (تحقق) |
| IA-5 | وظائف لا مكانًا واضحًا لها | تعديل مفتاح النوع `SaveTypeQuota` بلا مستدعٍ (G4 — إبقاء بقرار مالك) | توثيق فقط | محسوم |

## 4) صفحات هبوط الوحدات (Module Landing) — تصور مرحلة 3

سابقًا كان كل NavItem يفتح نافذة MDI مكبَّرة مباشرة. **مُنفَّذ (المرحلة 3 — كومِيت `732d7be` على PR #1):** كل مجموعة من المجموعات الست (الموظفون/الجداول/الحضور/الإجازات/الحركات/الإدارة) تفتح أولًا صفحة هبوط `FrmModuleHome` («نظرة عامة»): روابط مهام المجموعة تُبنى من القائمة نفسها عبر `FrmMain.CollectNavLinks` (مصدر واحد للحقيقة — أي NavItem يضاف لاحقًا يظهر تلقائيًا على صفحة الهبوط، والمجموعتان home/reports مستثناة عمدًا) + قسم تنبيهات مقصوص على وحدات المجموعة من `AlertsBLL.Summary()`، قراءة فقط بالكامل، بلا بيانات تجريبية وبلا أزرار بلا وظائف. **القاعدة:** كل رابط يقابل `OpenModule` موجود فعلًا.

## 5) الوحدات غير المترابطة (X) وقراراتها

- **X3** (HR.BLL → HR.Services ReportEngine يحرس `Reports.View` بنفسه): مقبول موثق — لا تغيير (الأدلة: `ReportEngine.cs:16-17`).
- **المعمار العام** HR.UI → HR.BLL → HR.DAL (+ Entities/Helpers/Services): يحفظ كما هو — القيد صريح في البرومبت.
