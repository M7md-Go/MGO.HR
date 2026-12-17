# توثيق الشاشات — الوحدة: المعاملات — المأموريات والإضافي والجزاءات (المرحلة السابعة — بند 7-أ)

> النموذج المعتمد §7 من مخطط المنتج المؤسسي: وثيقة مكتوبة من قراءة فعلية للكود المصدري
> لشاشات وحدة المعاملات الخمس (FrmMissions وFrmMissionEdit وFrmOvertime وFrmPenalties وFrmPenaltyEdit)
> وليست من أسماء النوافذ. المصدر: فرع الكود `vibe/moderntime2-phase1-audit-5a98c5` (آخر كومِيت `7cfc11b`) —
> خمسة ملفات شاشة (394+287+307+297+293 = 1578 سطرًا) وثلاثة أصناف BLL (MissionBLL 164 وOvertimeBLL 91 وPenaltyBLL 139)؛
> كل الأرقام والأدلة أدناه من الكود الحرفي.
> عكس نمط LEAVES.md: لا عائلات تحرير مدموجة — كل حوار قسم مستقل بجدول 16 عنصرًا وفق نص بند 7-أ.
> لا قرار صلاحيات معلَّق في هذه الوحدة: كل البوابات ظاهرة في UI وخلفيًا في BLL.

---

## 1. FrmMissions — إدارة المأموريات (الشاشة الرئيسية)

| # | العنصر | الوصف كما هو مبني |
|---|---|---|
| 1 | اسم الشاشة | FrmMissions («إدارة المأموريات — اعتماد وإعفاء من حساب الحضور») — MDI child 1050×600 مع `Theme.Apply(this,false)` |
| 2 | الوحدة الرئيسية | المعاملات والإضافي والجزاءات (معرِّف القائمة `missions`) |
| 3 | الغرض | دورة حياة المأمورية: إنشاء، تعديل، اعتماد، رفض — مع خيار الإعفاء من حساب الحضور لأيام المأمورية |
| 4 | المستخدمون المستهدفون | مسؤولو شؤون العاملين والمعتمدون (أصحاب Missions.Approve) ومانحو Mission.Create / Missions.Edit |
| 5 | الصلاحيات المطلوبة | فتح عبر NavItem؛ زرّا الاعتماد/الرفض خلف `HasPermission("Missions.Approve")` (FrmMissions.cs:181–182)؛ الإضافة/التعديل غير معطَّلين في UI — الحماية الفعلية داخل MissionBLL (Create `RequireAny(Mission.Create, Missions.Approve)`، Update `RequireAny(Missions.Edit, Missions.Approve)`، قاعدة 16) — الإخفاء عرض فقط والبوابة الحقيقية BLL |
| 6 | مصادر البيانات | `MissionBLL.Search(status, employeeId, fromDate, toDate)` و`GetById` و`Create` و`Update` و`Approve` و`Reject` — لا SQL في الواجهة |
| 7 | الإجراءات المتاحة | 5 أزرار في شريط 88px: تحديث، مأمورية جديدة، تعديل، اعتماد، رفض + قائمة سياق 5 عناصر على الشبكة (اعتماد/رفض/فتح / عرض/فاصل/طباعة `GridPrintHelper.Print(_grid, "قائمة المأموريات")`)؛ Reload متزامنة |
| 8 | الفلاتر | حالة (4 قيم: «كل الحالات»/«معلّق»/«معتمد»/«مرفوض» ← ""/Pending/Approved/Rejected)، موظف (`EmployeeResolve.ToId`)، من/إلى (ShowCheckBox؛ الافتراضي شهر للخلف وللأمام AddMonths(−1)/(+1)) |
| 9 | الأعمدة | 9 أعمدة: الكود، الموظف، من (yyyy-MM-dd + وقت HH:mm عند وجوده)، إلى (كذلك)، المكان، السبب، إعفاء حضور («نعم»/«لا» من IsExemptAtt)، الحالة (مترجمة)، المُعتمِد (`UserNames.For`) + `Theme.StyleGrid` و`StyleStatusColumn(_grid,"Status")` |
| 10 | الحالات | تلوين عبر UpdateStatusIndicators على SelectionChanged: Approved→StatusOk، Rejected→StatusBad، غير ذلك StatusWarn؛ عدّاد نتائج `_lblCount` من `ListScreens.CreateCountLabel()` (FrmMissions.cs:143)؛ رسالة فراغ «لا توجد مأموريات في الفترة المحددة.» عبر `ListScreens.CreateEmptyLabel` + `UpdateEmpty` (:175، :263) |
| 11 | رسائل التحقق | «اختر مأمورية من القائمة أولًا.» عند الاعتماد/الرفض/التعديل بلا تحديد؛ «لا يمكن تعديل مأمورية معتمدة.»؛ «لا يمكن تعديل مأمورية مرفوضة — أنشئ مأمورية جديدة.»؛ الاعتماد يُنجِز برسالة «تم اعتماد المأمورية؛ سيتجاهل محرك الحضور أيامها إذا كانت معفاة.» |
| 12 | الشاشات المرتبطة | FrmMissionEdit (مأمورية جديدة/تعديل — ShowDialog ثم Reload عند OK) |
| 13 | التقارير المرتبطة | طباعة الشبكة (قائمة السياق → GridPrintHelper.Print بعنوان «قائمة المأموريات») |
| 14 | قواعد العمل | الاعتماد/الرفض Pending-only بقفل شهري `MonthLockBLL.EnforceOpen(start,end)` + Audit (قاعدة 16)؛ ValidateContent: موظف>0، تواريخ مطلوبة، End>=Start، أوقات تُطبَّع `TextNormalizer.NormalizeTimeText` وتُقبل HH:mm (0..24)، مكان ≤150؛ IsExemptAtt=نعم يعني تجاهل محرك الحضور لأيام المأمورية؛ Search بحد 1000 |
| 15 | حالة التنفيذ الحالية | كاملة — معايير المرحلة الثانية مطبقة: 6.5 (عدّاد وفراغ) و6.7 (Enter في `_txtEmployee` يعيد Reload، KeyDown FrmMissions.cs:103)؛ Reload متزامنة |
| 16 | التغييرات المقترحة | لا فجوة وظيفية أو جردية موثقة (§1-ز) |

---

## 2. FrmMissionEdit — إضافة/تعديل مأمورية (حوار)

| # | العنصر | الوصف كما هو مبني |
|---|---|---|
| 1 | اسم الشاشة | FrmMissionEdit — حوار 470×470 FixedDialog |
| 2 | الوحدة الرئيسية | المعاملات والإضافي والجزاءات (يُفتح من FrmMissions) |
| 3 | الغرض | إضافة/تعديل/عرض مأمورية: الموظف، الفترة والأوقات، المكان، السبب، وإعفاء الحضور |
| 4 | المستخدمون المستهدفون | أصحاب Mission.Create / Missions.Edit / Missions.Approve حسب الإجراء (إنشاء/تعديل/فتح-عرض) |
| 5 | الصلاحيات المطلوبة | لا بوابة داخل الحوار؛ الحماية عند الحفظ داخل MissionBLL (Create `RequireAny(Mission.Create, Missions.Approve)`، Update `RequireAny(Missions.Edit, Missions.Approve)` + حارسا الحالة والقفل المزدوج، قاعدة 16) — الإخفاء عرض فقط |
| 6 | مصادر البيانات | `MissionBLL.GetById` عبر LoadMission (التعديل)؛ الحفظ عبر `Create`/`Update` — لا SQL في الواجهة |
| 7 | الإجراءات المتاحة | Save وCancel بنمط 6.6 (`StylePrimaryButton`/`StyleSecondaryButton` + AcceptButton/CancelButton) |
| 8 | الفلاتر | لا فلاتر (حوار تحرير) |
| 9 | الأعمدة | لا شبكة (حوار تحرير) — الحقول: الموظف *، تاريخا البداية/النهاية *، وقتا HH:mm اختياريان، المكان، السبب، إعفاء الحضور |
| 10 | الحالات | تسمية حية `_lblEmployeeName` تعرض اسم الموظف أثناء الكتابة (`EmployeeResolve.FromText`) |
| 11 | رسائل التحقق | وقتا البداية/النهاية RTL=No مع تلميحَي HH:mm؛ التحقق الفعلي داخل MissionBLL.ValidateContent (موظف>0، تواريخ مطلوبة، End>=Start، أوقات HH:mm ضمن 0..24 بعد `TextNormalizer.NormalizeTimeText`، مكان ≤150) |
| 12 | الشاشات المرتبطة | FrmMissions (النادي — ShowDialog ثم Reload عند OK) |
| 13 | التقارير المرتبطة | لا شيء مباشرة |
| 14 | قواعد العمل | `_chkExempt` (إعفاء من حساب الحضور) افتراضي مفعَّل — وهو السلوك الافتراضي للمأمورية؛ المكان MaxLength=150؛ السبب متعدد الأسطر؛ الحفظ يمر بقفل الشهر `MonthLockBLL.EnforceOpen` وAudit (قاعدة 16) |
| 15 | حالة التنفيذ الحالية | كاملة — نمط النوافذ التحريرية 6.6 مطبق (أزرار أولية/ثانوية + Accept/Cancel) |
| 16 | التغييرات المقترحة | لا فجوة وظيفية أو جردية (§1-ز) |

---

## 3. FrmOvertime — الساعات الإضافية (سجل قراءة-فقط)

| # | العنصر | الوصف كما هو مبني |
|---|---|---|
| 1 | اسم الشاشة | FrmOvertime («الساعات الإضافية — الاعتماد من حساب الحضور والمحرك») — MDI child 1000×560 مع `Theme.Apply(this,false)` |
| 2 | الوحدة الرئيسية | المعاملات والإضافي والجزاءات (معرِّف القائمة `overtime`) |
| 3 | الغرض | سجل قراءة-فقط لسطور الإضافي المحسوبة من الحضور/المحرك أو اليدوية — مع دورة اعتماد/رفض |
| 4 | المستخدمون المستهدفون | معتمدو الإضافي (Overtime.Approve) وأصحاب Attendance.Overtime / Attendance.Edit |
| 5 | الصلاحيات المطلوبة | لا إضافة/تعديل/حذف في الشاشة إطلاقًا؛ زرّا الاعتماد/الرفض خلف `AppContext.HasAnyPermission(new string[] { "Overtime.Approve", "Attendance.Overtime", "Attendance.Edit" })` (FrmOvertime.cs:161)؛ الحماية داخل OvertimeBLL (Approve/Reject `RequireAny(...)` + قفل تاريخ الإضافي + Audit، قاعدة 14) — الإخفاء عرض فقط |
| 6 | مصادر البيانات | `OvertimeBLL.Search(fromDate, toDate, employeeId, status)` — المحرك يكتب Source=Auto وفق `Sch.OTRequiresApprove` (قاعدة 14)؛ لا SQL في الواجهة |
| 7 | الإجراءات المتاحة | تحديث، اعتماد، رفض (Confirm قبل كل منهما) + عدّاد نتائج `ListScreens.CreateCountLabel()` (FrmOvertime.cs:127) ورسالة فراغ «لا توجد حركات إضافي في الفترة المحددة.» (:155، UpdateEmpty :221)؛ Enter في حقل الموظف يعيد Reload (:99)؛ Reload متزامنة |
| 8 | الفلاتر | حالة (4 قيم: «كل الحالات»/«معلّق»/«معتمد»/«مرفوض» ← ""/Pending/Approved/Rejected)، موظف (`EmployeeResolve.ToId`)، من/إلى (ShowCheckBox) |
| 9 | الأعمدة | 9 أعمدة: الكود، الموظف، التاريخ، مخطط (د)، فعلي (د)، المحتسَب (د)، المعامل (بصيغة "0.##" للقيمة)، المصدر («المحرك» إذا `Source != "Manual"` وإلا «يدوي»)، الحالة (`OvertimeBLL.StatusName`) + `Theme.StyleStatusColumn(_grid,"Status")` |
| 10 | الحالات | عمود الحالة مترجم وملوَّن عبر StyleStatusColumn؛ قيم الحالة Pending/Approved/Rejected (ثوابت OvertimeBLL.StatusPending/StatusApproved/StatusRejected) |
| 11 | رسائل التحقق | «اختر سطرًا من القائمة أولًا.» عند الاعتماد/الرفض بلا تحديد؛ «السطر معتمد بالفعل.» عند اعتماد سطر Approved؛ تأكيد «اعتماد ساعات {الموظف} ({التاريخ})؟» و«رفض ساعات {الموظف} ({التاريخ})؟» |
| 12 | الشاشات المرتبطة | لا حوار تحرير — مصدر السطور هو محرك الحضور أو الإدخال اليدوي خارج هذه الشاشة |
| 13 | التقارير المرتبطة | `OvertimeBLL.FormatMinutes` (H:mm) للتقارير (قاعدة 14)؛ لا طباعة في هذه الشاشة |
| 14 | قواعد العمل | الاعتماد/الرفض Pending-only بقفل تاريخ الإضافي (`GetOtDate`) + SetStatus + Audit «Overtime.Approve/Overtime.Reject» (قاعدة 14)؛ Search بحد 1000؛ القراءة-فقط مقصودة: تصحيح الإضافي يبدأ من الحضور لا من هذا السجل |
| 15 | حالة التنفيذ الحالية | كاملة وظيفيًا — سجل قراءة-فقط مع دورة اعتماد؛ 6.5 (عدّاد وفراغ) و6.7 (Enter) مطبقة |
| 16 | التغييرات المقترحة | لا فجوة وظيفية أو جردية موثقة (§1-ز) |

---

## 4. FrmPenalties — إدارة الجزاءات

| # | العنصر | الوصف كما هو مبني |
|---|---|---|
| 1 | اسم الشاشة | FrmPenalties («إدارة الجزاءات — إنذار، خصم، جزاء، غياب، مخالفة») — MDI child 1050×600 مع `Theme.Apply(this,false)` |
| 2 | الوحدة الرئيسية | المعاملات والإضافي والجزاءات (معرِّف القائمة `penalties`) |
| 3 | الغرض | دورة حياة الجزاء: إنشاء، تعديل، حذف لأنواع الإنذار والخصم والجزاء والغياب والمخالفة |
| 4 | المستخدمون المستهدفون | مسؤولو شؤون العاملين وأصحاب Penalties.Add / Penalties.Delete |
| 5 | الصلاحيات المطلوبة | أزرار جديدة/تعديل/حذف خلف `AppContext.HasAnyPermission(new string[] { "Penalties.Add", "Penalties.Delete" })` (FrmPenalties.cs:160–163)؛ الحماية داخل PenaltyBLL (Create/Update `RequirePermission("Penalties.Add")`، Delete `RequireAny("Penalties.Delete", "Penalties.Add")`، قاعدة 17) — الإخفاء عرض فقط والبوابة الحقيقية BLL |
| 6 | مصادر البيانات | `PenaltyBLL.Search(employeeId, fromDate, toDate, typeCode)` — `TypeName` من ثوابت الأنواع (قاعدة 17)؛ لا SQL في الواجهة |
| 7 | الإجراءات المتاحة | تحديث، جديدة، تعديل، حذف (Confirm قبل الحذف) + عدّاد نتائج `ListScreens.CreateCountLabel()` (FrmPenalties.cs:143) ورسالة فراغ «لا توجد جزاءات في الفترة المحددة.» (:154، UpdateEmpty :221)؛ Enter في حقل الموظف يعيد Reload (:109)؛ Reload متزامنة |
| 8 | الفلاتر | نوع (6 قيم: «كل الأنواع»/«إنذار»/«خصم»/«جزاء»/«غياب»/«مخالفة» ← TypeCodes ""/Warning/Deduction/Penalty/Absence/Violation)، موظف (`EmployeeResolve.ToId`)، من/إلى (ShowCheckBox؛ الافتراضي شهر للخلف وإلى DateTime.Now) |
| 9 | الأعمدة | 8 أعمدة بلا عمود حالة: الكود، الموظف، تاريخ المخالفة، تاريخ الجزاء، النوع (`PenaltyBLL.TypeName`)، القيمة (N2 أو «-» للفراغ)، السبب، سجَّله (`UserNames.For` على IssuedBy) |
| 10 | الحالات | لا عمود حالة ولا تلوين حالة (الجزاء سطر نهائي بلا دورة اعتماد — خلافًا للمأموريات والإضافي) |
| 11 | رسائل التحقق | «اختر جزاءً من القائمة أولًا.» عند التعديل/الحذف بلا تحديد؛ تأكيد الحذف: «حذف جزاء ({النوع}) للموظف {الموظف}؟ ستبقى العملية في سجل العمليات.» |
| 12 | الشاشات المرتبطة | FrmPenaltyEdit (جديدة/تعديل — ShowDialog ثم Reload عند OK) |
| 13 | التقارير المرتبطة | لا طباعة في هذه الشاشة |
| 14 | قواعد العمل | Create/Update بقفل شهري (PenaltyDate أو AttDate إن وُجدت) + Audit «Penalty.Create/Penalty.Update»؛ Delete حذف فعلي (لا FKs) بقفل + Audit محفوظ (قاعدة 17)؛ ValidateContent: موظف، PenaltyDate مطلوبة، TypeCode ضمن الخمسة، Amount ≥ 0؛ Search بحد 1000 |
| 15 | حالة التنفيذ الحالية | كاملة وظيفيًا — فلاتر وشبكة وحماية BLL مطبقة؛ 6.5 (عدّاد وفراغ) و6.7 (Enter) مطبقة |
| 16 | التغييرات المقترحة | لا فجوة وظيفية أو جردية موثقة (§1-ز) |

---

## 5. FrmPenaltyEdit — إضافة/تعديل جزاء (حوار)

| # | العنصر | الوصف كما هو مبني |
|---|---|---|
| 1 | اسم الشاشة | FrmPenaltyEdit — حوار 470×420 FixedDialog |
| 2 | الوحدة الرئيسية | المعاملات والإضافي والجزاءات (يُفتح من FrmPenalties) |
| 3 | الغرض | إضافة/تعديل جزاء: الموظف، تاريخا المخالفة والجزاء، النوع، القيمة، السبب |
| 4 | المستخدمون المستهدفون | أصحاب Penalties.Add (إنشاء/تعديل — البوابة داخل PenaltyBLL) |
| 5 | الصلاحيات المطلوبة | لا بوابة داخل الحوار؛ الحماية عند الحفظ داخل PenaltyBLL (Create/Update `RequirePermission("Penalties.Add")` + قفل مزدوج + Audit، قاعدة 17) — الإخفاء عرض فقط |
| 6 | مصادر البيانات | `PenaltyBLL.GetById` عبر LoadPenalty (التعديل)؛ الحفظ عبر `Create`/`Update`؛ أنواع الجزاء من ثوابت PenaltyBLL عبر BindingSource في LoadTypes؛ الموظف عبر `ResolveEmployeeById` (`EmployeeBLL.Search` PageSize=1 IncludeArchived) — لا SQL في الواجهة |
| 7 | الإجراءات المتاحة | Save وCancel بنمط 6.6 (`StylePrimaryButton`/`StyleSecondaryButton` + AcceptButton/CancelButton) |
| 8 | الفلاتر | لا فلاتر (حوار تحرير) |
| 9 | الأعمدة | لا شبكة (حوار تحرير) — الحقول: الموظف *، تاريخ المخالفة (اختياري ShowCheckBox)، تاريخ الجزاء *، النوع *، القيمة، السبب |
| 10 | الحالات | القيمة `_numAmount` NumericUpDown 0..10,000,000 بخانتين عشريتين — الصفر يُحفظ null (جزاء بلا مبلغ مالي كالإنذار) |
| 11 | رسائل التحقق | التحقق الفعلي داخل PenaltyBLL.ValidateContent: موظف مطلوب، PenaltyDate مطلوبة، TypeCode ضمن الأنواع الخمسة، Amount ≥ 0 |
| 12 | الشاشات المرتبطة | FrmPenalties (النادي — ShowDialog ثم Reload عند OK) |
| 13 | التقارير المرتبطة | لا شيء مباشرة |
| 14 | قواعد العمل | النوع قاموس مغلق من 5 أنواع بثوابت PenaltyBLL (Warning/Deduction/Penalty/Absence/Violation)؛ تاريخ المخالفة اختياري (AttDate) وتاريخ الجزاء مطلوب (PenaltyDate)؛ الحفظ يمر بقفل الشهر وAudit (قاعدة 17) |
| 15 | حالة التنفيذ الحالية | كاملة — نمط النوافذ التحريرية 6.6 مطبق (أزرار أولية/ثانوية + Accept/Cancel) |
| 16 | التغييرات المقترحة | لا فجوة وظيفية أو جردية (§1-ز) |

---

## ملحق الوثيقة — حدود التغطية

- التغطية: 5 ملفات شاشة عبر 5 أقسامًا — لا عائلات تحرير مدموجة (كل حوار قسم مستقل بجدول 16 عنصرًا وفق نص بند 7-أ).
- معايير 6.5 (عدّاد النتائج `ListScreens.CreateCountLabel()` ورسالة الفراغ `CreateEmptyLabel`) و6.7 (Enter في حقل الموظف) مطبقة في الشاشات الثلاث الرئيسية (FrmMissions وFrmOvertime وFrmPenalties) — لا فجوة جردية أو وظيفية (§1-ز) ولا فجوة توحيد عرض في هذه الوحدة.
- نمط 6.6 (نوافذ تحريرية: أزرار أولية/ثانوية + Accept/Cancel) مطبق في الحوارين FrmMissionEdit وFrmPenaltyEdit؛ لا 6.8 في هذه الوحدة — Reload متزامنة في الشاشات الثلاث الرئيسية.
- المصدر: فرع الكود `vibe/moderntime2-phase1-audit-5a98c5` (آخر كومِيت `7cfc11b`).
- لم تُختبر: المظهر البصري وRTL (اختبارات G5 عند المالك)؛ هذه الوثيقة توثيقية من الكود ولا تغيِّر أي سلوك.
