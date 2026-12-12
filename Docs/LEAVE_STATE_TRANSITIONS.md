# دورة حياة طلب الإجازة — آلة الحالات (State Transition Diagram)

> المرحلة الرابعة من خطة إعادة الهيكلة (Leave Management). هذا المستند **يوثّق السلوك الحالي الفعلي**
> كما هو مُنفَّذ في الكود (تم فحصه سطرًا بسطر) — لا يغيّر أي حالة أو انتقال.
> الحالات الخمس الحالية: `Pending / Approved / Rejected / Posted / Cancelled` — لم يُغيَّر معناها (قاعدة المرحلة 10).

## 1. المخطط

```
                 Create (Leave.Create | Leaves.Approve)
                        │  تحقق: المحتوى + قفل الشهر + أيام المحرك
                        │        + عدم التداخل + كفاية الرصيد
                        ▼
                   ┌─────────┐
     Update        │ Pending │──── Reject (Leaves.Approve) ────► Rejected ────┐
 (Leaves.Edit |    └────┬────┘   مع سبب الرفض (يُسجَّل في العمود)              │ تعديل
  Leaves.Approve)       │                                                     │ سبب الرفض
  تعديل المحتوى فقط     │ Approve (Leaves.Approve)                            │ فقط
                        │        إعادة فحص الرصيد + قفل الشهر                 │ (SetRejectReason)
                        ▼                                                     │
                   ┌──────────┐                                               │
                   │ Approved │                                               │
                   └────┬─────┘                                               │
                        │ Post (Leave.Post)                                   │
                        │  حركة LeaveDeduction في الدفتر — مرة واحدة بالضبط    │
                        │  (idempotent) + لقطة السياسة + قفل الشهر            │
                        ▼                                                     │
                   ┌────────┐                                                 │
                   │ Posted │──── Cancel (Leave.Post) ────► Cancelled         │
                   └────────┘   حركة عكسية LeaveCancellation                  │
                                (الحركة الأصلية لا تُعدَّل ولا تُحذف)           │
                                                                              ▼
                                                                   (حالة نهائية عمليًا)
```

**الحالات النهائية:** `Posted` (لا يعود إلا عبر الإلغاء الموثق) و `Rejected` (لا يُعدَّل إلا سبب الرفض) و `Cancelled`.
لا يوجد أي مسار عام يُعيد طلبًا Posted/Cancelled/Rejected إلى Pending.

## 2. جدول الانتقالات (كما هو مُنفَّذ)

| الانتقال | الدالة | الحارس النقي | الصلاحية | قيود إضافية | الأثر في دفتر الحركات | التدقيق |
|---|---|---|---|---|---|---|
| إنشاء → Pending | `LeaveBLL.Create` | — | `Leave.Create` أو `Leaves.Approve` | تحقق المحتوى + `MonthLockBLL.EnforceOpen` + أيام محرك الإجازات + `HasOverlappingRequests` + كفاية الرصيد | **لا يوجد** — لا يُخصم شيء عند الإنشاء (قاعدة 9) | `Leave.Create` |
| تعديل (من Pending فقط) | `LeaveBLL.Update` | — | `Leaves.Edit` أو `Leaves.Approve` | الطلب المعتمد/المرفوض يُرفض تعديله صراحةً برسالة عربية | لا يوجد (الرصيد يُعاد بناؤه من المعتمد) | `Leave.Update` |
| Pending → Approved | `LeaveBLL.Approve` | `CanApprove` | `Leaves.Approve` | `MonthLockBLL.EnforceOpen` + إعادة فحص الرصيد | لا يخصم — الخصم عند الترحيل فقط | `Leave.Approve` |
| Pending → Rejected | `LeaveBLL.Reject` | `CanReject` | `Leaves.Approve` | يُسجَّل سبب الرفض | لا يوجد | `Leave.Reject` |
| تعديل سبب الرفض | `LeaveBLL.SetRejectReason` | — | `Leaves.Approve` | للمرفوضة فقط + قفل الشهر | لا يوجد | `Leave.RejectReason` |
| Approved → Posted | `LeaveWorkflowBLL.PostLeave` | `CanPost` | `Leave.Post` | قفل الشهر + إعادة فحص الرصيد وقت الترحيل (قد تكون الموافقة قديمة) + `LeaveLedgerDAL.InsertIdempotent` | حركة `LeaveDeduction` سالبة بمقدار الأيام — **مرة واحدة بالضبط**، والثانية تُرمى BusinessException | `Leave.Post` |
| Posted → Cancelled | `LeaveWorkflowBLL.CancelPosted` | `CanCancelPosted` | `Leave.Post` | للمُرحَّلة فقط + حركة عكسية idempotent | حركة عكسية `LeaveCancellation` موجبة — الحركة الأصلية محفوظة دون مساس | `Leave.CancelPosted` |
| العودة المبكرة | `EarlyReturnBLL` (تسجيل/اعتماد) | — | `Leaves.EarlyReturn` (+ `Leaves.Approve` للاعتماد) | الاسترداد = المرحّل ناقص المستهلك فعليًا، ولا يكون سالبًا (LW8) | حركة `ReturnAdjustment` | مسجَّل |

**الإلغاء قبل الاعتماد:** الطلبات غير المرحَّلة تُدار عبر قنوات الرفض/التعديل أعلاه؛ الإلغاء الموثّق بحركة عكسية مخصص للطلبات المُرحَّلة (Posted) لأنها الوحيدة التي أثّرت على الرصيد.

## 3. حماية عدم الخصم المزدوج (قاعدتا 10 و23)

ثلاث طبقات مستقلة، أي طبقة تكفي لمنع الخصم المزدوج:

1. **حارس الحالة:** `CanPost(status)` — Approved فقط (LW1/LW10).
2. **حارس الدفتر:** `LeaveLedgerDAL.InsertIdempotent` — تُرجع -1 إذا وُجدت حركة `(LeaveId, EntryKind)` مطابقة، فترفض العملية حتى لو قال عمود الحالة غير ذلك.
3. **حارس الإلغاء:** `CanCancelPosted` + `InsertIdempotent` للحركة العكسية — الإلغاء المزدوج مستحيل.

## 4. أنواع حركات الدفتر (EntryKind)

`LeaveDeduction` (ترحيل)، `LeaveCancellation` (عكس الإلغاء)، `LeaveAdjustment` (تسوية رصيد)،
`AdministrativeCorrection` (تسوية إدارية)، `CarryForwardIn/Out` (ترحيل الأرصدة بين السنوات)،
`PermissionDeduction` (خصم الأذونات بالساعات)، `ReturnAdjustment` (العودة المبكرة)، `OpeningBalance` (رصيد افتتاحي).
كل حركة تسجّل: الموظف، النوع، السنة المالية، القيمة، قبل/بعد، مرجع الطلب، المستخدم، الوقت، الملاحظات.

## 5. مسؤولية الكلاسات

| الكلاس | المسؤولية الوحيدة |
|---|---|
| `HR.BLL/LeaveEngine/*` | الحساب النقي فقط (بلا قاعدة بيانات) — الاعتيادية، العارضة، المرضية، الاستحقاق، الترحيل، الأذونات |
| `HR.BLL/Leaves/LeaveBLL` | الواجهة الموحّدة: CRUD الطلبات + الاعتماد/الرفض + الأرصدة |
| `HR.BLL/LeaveManagement/LeaveWorkflowBLL` | دورة Posted: الترحيل والإلغاء والتسويات + آلة الحالة النقية + الدفتر |
| `LeavePolicyStore` | لقطات السياسات وإصداراتها (كل طلب يُرحَّل يحمل نسخة سياسة وقت الترحيل) |
| `LeaveConflictBLL` | فحص التداخلات المركزي (إجازة/إجازة، إجازة/مأمورية، إجازة/إذن، حضور، ورديات) |
| `EarlyReturnBLL` / `PartTimeBLL` / `SickCycleBLL` / `CarryForwardBLL` | العودة المبكرة / العمل بعض الوقت / الدورات المرضية / ترحيل الأرصدة |

## 6. الاختبارات الانحدارية المغلِفة لهذه الآلة

| الاختبار | ما يقفله |
|---|---|
| LW1 | CanPost: Approved فقط |
| LW2 | رياضيات الدفتر (قبل/بعد، إشارات) |
| LW8 | استرداد العودة المبكرة لا يكون سالبًا |
| LW9 | ثوابت EntryKind مميزة وغير فارغة |
| **LW10 (جديد — المرحلة 4)** | **مصفوفة الانتقالات الكاملة**: 5 حالات مخزنة + null/فارغ × 4 قرارات — قرار قانوني واحد لكل حالة، وPosted نهائي |
| **LW11 (جديد)** | **تثبيت الحالات وأنواع الحركات على حروفها الحرفية في قاعدة البيانات** (إعادة التسمية ستُيتم الصفوف المخزنة) |
| **LW12 (جديد)** | **الحركة العكسية للإلغاء تعيد الرصيد بالضبط** (خصم −d ثم إلغاء +d = لا عمل) للأيام الصحيحة والكسورية |

الاختبارات كلها نقية (بلا قاعدة بيانات وبلا جلسة) — النتائج متطابقة على Access وPostgreSQL بالضرورة الحسابية.
