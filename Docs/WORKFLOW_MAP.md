# WORKFLOW_MAP.md — خرائط دورات العمل (تصميم موثق من الحالات الفعلية)

**الحالة:** وثيقة تصميم — لا تغيير في الحالات أو انتقالاتها (قاعدة صريحة). كل ما هنا مقروء من الكود: `LeaveWorkflowBLL` (الحالات + حرس الانتقالات المُختبرة LW1/LW10)، `MonthLockBLL.EnforceOpen`، `ScheduleBLL`، وBLL الاعتمادات الأربعة الموسعة [U1].

## 1) دورة الإجازة (النواة — مُختبرة بالكامل)

```
Pending ──approve──▶ Approved ──post──▶ Posted ──cancel-post──▶ Cancelled
   │                    │
   └──reject──▶ Rejected┘ (نهائية)

حرس الانتقالات (كود فعلي مُختبر):
  CanApprove/CanReject: من Pending فقط
  CanPost: من Approved فقط
  CanCancelPosted: من Posted فقط
  الخصم: مرة واحدة فقط عند الترحيل (حركة LeaveDeduction لايدية InsertIdempotent)
  الإلغاء: حركة عكسية LeaveCancellation — الأصل لا يُعدل ولا يُحذف (قاعدة 13.3/11)
```

| السؤال | الجواب (من الكود) |
|---|---|
| من يبدأ؟ | صاحب `Leave.Create` (طلب) |
| من يعتمد/يرفض؟ | `Leaves.Approve` — من Pending فقط |
| من يرحّل؟ | `Leave.Post` — من Approved فقط + `MonthLockBLL.EnforceOpen` |
| شروط الترحيل | رصيد كافٍ **عند لحظة الترحيل** (إعادة فحص)، أيام > 0 |
| أثر الاعتماد | لا خصم — قرار إداري فقط (قاعدة 13) |
| أثر الترحيل | LeaveLedger (خصم) + PolicySnapshot + Posted |
| الإلغاء | Posted فقط → حركة عكسية + Cancelled |
| الإجازة المرضية | عند الترحيل: تسجيل شرائح الدورة في SickCycles/SickConsumptions [G3 — 8b3cf6f]، الفشل معزول تدقيقيًا |
| التدقيق | AuditBLL.Log لكل انتقال (`Leave.Approve/Reject/Post/CancelPost/AdjustBalance`) |

**دورات موازية بنفس النمط (منقوشة عن النواة):** الأذونات بالساعات (`LeavePermissionBLL` — Pending→Approve، الخصم نمط A/B)، المأموريات، الإضافي (`OvertimeBLL.StatusPending` — يظهر في التنبيهات [U1])، تصحيحات الحضور (`AttendanceAdjustmentBLL.Browse(StatusPending)` [U1])، العودة المبكرة (`EarlyReturnBLL` — `ApprovedBy == null` هو عداد التنبيه [U1]).

## 2) دورة الجدول الشهري

```
تحرير (Schedule.Edit) ──▶ اعتماد (Schedule.Approve) ──▶ قفل (System.MonthLock)
        ▲                          │
        └── طلبات تعديل بعد الاعتماد (schedchanges) ──┘
```
- التعديل بعد الاعتماد يمر عبر `FrmScheduleChanges` (سجل طلبات — الأدلة: NavItem `schedchanges`).
- الفتح الشهري محروس `MonthLockBLL.EnforceOpen` قبل أي كتابة على أشهر مغلقة (يُستدعى في PostLeave وكل مسارات الكتابة).
- **M1 (التغطية/CSV):** أدوات تحقق فوري داخل الشاشة — مؤجَّلة بقرار المالك في مكانها.

## 3) دورة الحضور

```
بصمة (جهاز zkemkeeper / Excel / CVL) ──▶ سجلات خام (FingerprintLogs)
   ──▶ محرك الحضور (FrmAttendanceCalc) ──▶ يومي محسوب (تأخير/انصراف مبكر/غياب)
   ──▶ تصحيح يدوي = طلب (AttendanceAdjustmentBLL: Pending→اعتماد) ──▶ إعادة حساب
```
- الاستيراد من Excel معطَّل افتراضيًا (مفتاح إعداد — موثق في الجرد).
- استثناءات الحضور سجل قراءة + تصحيح عبر طلب معتمد، لا تعديل مباشر.

## 4) دورة الأرصدة

```
استحقاق سنوي (EntitlementCalculator عبر فترات ونسب) ──▶ رصيد افتتاحي/مُدخل
   ──▶ خصم عند الترحيل ──▶ ترحيل سنوات (CarryForwardCalculator: حد/انتهاء/كسور)
   ──▶ تسويات: Leaves.Adjust (LeaveAdjustment أو AdministrativeCorrection موثقة بالسبب)
```
- دفتر الحركات `LeaveLedger` هو مصدر الحقيقة (تقرير 3 من قاعدة 21 — `Entries` ببوابة رباعية).
- الإلغاء لا يعيد الكتابة على الخصم: حركة عكسية فقط، والأصل محفوظ (قاعدة 11). **قرار المالك (G3b — كومِت c21eb0a على PR #1):** عند إلغاء ترحيل طلب مرضي يُعكَس أيضًا سجل استهلاك الدورة (`SickConsumptions` يُحذف بـ LeaveId مع بند تدقيق `Leave.SickConsumption.Reversed`، والفشل معزول بـ `Leave.SickConsumption.Reverse.Failed`) — الديفتر لا يُلمس.

## 5) الأمان والإدارة

```
مستخدم (Users.Manage) ──▶ دور + مفاتيح (Roles.Manage) ──▶ RolePermissions (جدول DB — UserDAL)
كل عملية كتابة ──▶ AuditBLL.Log (فشل التدقيق لا يكسر العمل — لكنه يُسجل)
نسخ احتياطي/استعادة (Backup.Execute/Restore) ──▶ BackupLogs (MarkRestored متاح — G4 إبقاء)
قفل شهر (System.MonthLock) ──▶ يمنع الكتابة على الفترات عبر EnforceOpen
```

## 6) حالات لا تُغيَّر دون موافقة صريحة (مسجَّلة فارغة عمدًا)

لا يوجد أي انتقال حالة مقترح للتغيير في هذا التصميم. الإضافات الجديدة الوحيدة التي لمست الحالة = G3 (تسجيل توثيقي **بعد** Posted، بلا حالة جديدة) — مُنفَّذة بموافقة المالك.
