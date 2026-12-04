# CLEANUP_REPORT.md — تنظيف المشروع (المرحلة 13)

> المنهجية: مسح آلي لكل الأنواع (238 نوعًا) وكل الدوال العامة/الداخلية في HR.Entities/Helpers/DAL/BLL/Services
> مع عدّ مرجعي بحدود الكلمات عبر كامل الشجرة (شاملًا HR.UI وHR.Tests)، ثم تحقق يدوي بالسياق لكل مرشّح.
> قاعدة الالتزام: لا حذف لوظيفة موجودة لمجرد عدم استخدامها الظاهري (قاعدة البرومبت رقم 4).

## 1. المحذوف (بإثبات عدم استخدام مؤكد)

| الملف | السبب |
|---|---|
| `HR.Entities/RolePermission.cs` | الكيان مُعرَّف ولا يُشار إليه بأي شكل في أي ملف .cs (صفر مرجع). طبقة DAL تتعامل مع جدول `RolePermissions` حصريًا عبر SQL خام (`UserDAL.cs`: GetRolePermissionKeys/SetRolePermission بحذف/إدراج مباشر). **جدول قاعدة البيانات نفسه لم يُمَس.** |

> ملاحظات المسح: `DownloadSummary` (FingerprintBLL) و`TestFailureException` (TestHarness) ظهرا في المسح الآلي أولًا لكنهما إنذاران كاذبان — كلاهما مُستخدَم داخليًا في ملفه (نوع نتيجة خاصية/استثناء رمي).

## 2. دوال عامة بلا أي استدعاء (مرشّحة — أُبقيت عمدًا)

تُبقيت جميعها: حذفها يغيّر الواجهة العامة للطبقات، والقاعدة 4 تمنع الحذف على مجرد عدم الاستخدام الظاهري.
القرار فيها (حذف/إبقاء) قرار وظيفي يخص مالك المنتج.

| # | الموقع | الدالة | ملاحظة |
|---|---|---|---|
| 1 | HR.BLL/EmployeeBLL.cs:138 | `HardDelete` | حذف صارم لموظف — مرشّح طبيعي لصلاحية إدارية مستقبلية |
| 2 | HR.BLL/LeaveBLL.cs:347 | `SaveTypeQuota` | رصيد نوع الإجازة |
| 3 | HR.DAL/BackupDAL.cs:26 | `MarkRestored` | تسجيل استعادة نسخة |
| 4 | HR.DAL/DeviceDAL.cs:55 | `SerialExists` | تحقق تفرد الجهاز |
| 5 | HR.DAL/EmployeeDAL.cs:262 | `CountAttendanceLinks` | حماية من الحذف (فحص روابط حضور) |
| 6 | HR.DAL/EmployeeFileDAL.cs:45 | `CountByEmployee` | عدّ ملفات موظف |
| 7 | HR.DAL/LongLeaveDAL.cs:24 | `GetAllTypes` | أنواع الإجازات الطويلة |
| 8 | ~~HR.DAL/LookupDAL.cs~~ | `GetShifts` | **حُلَّت (R-05):** النسخة المكررة حُذفت — `ShiftDAL.GetAll` هو المصدر الوحيد |
| 9 | ~~HR.DAL/LookupDAL.cs~~ | `GetShiftByCode` | **حُلَّت (R-05):** النسخة المكررة حُذفت — `ShiftDAL.GetByCode` هو المصدر الوحيد |
| 10 | HR.DAL/ScheduleDAL.cs:218 | `GetApprovals` | اعتمادات الجدول |
| 11 | HR.DAL/UserDAL.cs:248 | `GetPermissionByKey` | صلاحية بمفتاح |
| 12 | HR.Helpers/TimeHelper.cs:37 | `MinutesToText` | مساعد تنسيق |
| 13 | HR.Helpers/TimeHelper.cs:67 | `IsCrossDay` | مساعد تقاطع اليوم |
| 14 | HR.Services/ZkGateway.cs:98 | `RefreshData` | غلاف late-binding لعقد SDK — عقد COM خارجي، يُبقى |

## 3. نظافة المستودع (فحص فعلي)

- لا ملفات `bin/` أو `obj/` متعقبة في Git (0 ملف).
- جميع المشاريع السبعة تُضمِّن المصدر بـ `**\*.cs` — لا ملفات يتيمة خارج الترجمة.
- لا ملفات مؤقتة، لا مجلدات Resources غير منظمة، لا نسخ DLL في الشجرة.
- `Database/ModernTime_Schema.sql` وحيد ومتزامن مع `DbInitializer` (فُحص في المرحلة 4).

## 4. ما لم يُنفَّذ ولماذا

- لا حذف لأي دالة من جدول §2 — بحكم القاعدة 4 (يُتطلب قرار وظيفي).
- لا حذف لأي جدول/حقل في قاعدة البيانات — القيد 5 والمرحلة 5 أثبتتا سلامة الاستخدام.
