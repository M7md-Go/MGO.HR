﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿# MASTER_DEVELOPMENT_ROADMAP.md — خريطة المراحل (MGO.HR 2.3.11 → Enterprise)

> **طبيعة الوثيقة**: تحويل خطة البرومبت المؤسسي الجديد (12 مرحلة، Phase-Based Development مع نقطة توقف
> بعد كل مرحلة وانتظار «تابع») إلى خريطة تنفيذ مرتبطة بالحالة الفعلية للمستودع — دون تكرار مضمون وثائق قائمة.
> **قيد حاكم**: لا تبدأ المرحلة التالية قبل موافقة المالك. لا تغيير قواعد عمل. لا ترقية .NET/C#.
> الحفاظ على Access وPostgreSQL. النسخة المرجعية: v2.3.11 على `bee3bfa` (فرع الكود `vibe/moderntime2-phase1-audit-5a98c5`).

---

## 0. حالة المراحل

| # | المرحلة | الحالة | المرجع/الدليل |
|---|---|---|---|
| صفر | الفحص الفني وخط الأساس | **مكتملة (بواسطة سابق + جسر)** | `TECHNICAL_AUDIT.md`، `BASELINE_REPORT.md`، `ENTERPRISE_FEATURE_INVENTORY.md`، `DEPENDENCY_MAP.md`، `DATABASE_COMPATIBILITY.md` + الجسر: `MASTER_TECHNICAL_AUDIT.md`، `MASTER_FEATURE_MATRIX.md`، `BASELINE_BUILD_REPORT.md` |
| 1 | الأساس التقني وقابلية التشغيل | **اكتملت جميع الوحدات (5.1–5.5)** — بانتظار قبول المالك والاختبارات البيئية (G5) | فرع الكود PR #1؛ التوثيق في DATABASE_COMPATIBILITY.md §8 وCHANGELOG_REFACTORING |
| 2 | Modern Enterprise UI | **مكتملة كاملة (2026-12-17) بموافقة المالك** — بما في مخرجات المرحلة الموثّقة (ختام الصف): 6.2 نظام التصميم + 6.3 FrmMain + 6.4 Dashboard + 6.5-أ/ب/ج/د/هـ/و/ز/ح/ط/ث/ج/د/و/هـ توحيد شاشات القوائم (42 شاشة، مع استبعادات/تأجيلات موثّقة) مكتملة (كومِيتات `82c3515`، `6e3ca73`+`279957f`، `b1829bd`، `10151f3`، `bc686d3`، `1937010`، `785af9d`، `49d424e`، `9413a0c`، `f9f265c`، `c1b6565`، `efba893`، `a282661`، `4b5ee09`، `f87b704`، `f7bb528`، `c078a84` على PR #1) — 6.6 توحيد النوافذ التحريرية بدأت: 6.6-أ مكتملة (كومِيت `f23c035` — توحيد أزرار الحوار عبر النوافذ التحريرية الستة عشر: 16 أولي + 16 ثانوي، FrmSettingEdit 210→216، CI أخضر تشغيل 49992520742) و6.6-ب مكتملة (كومِيت `7aca857` — توحيد أزرار الحوار في النافذتين غير الكلاسيكيتين المتبقيتين FrmEmployeeEdit وFrmRotationTemplateEdit، CI أخضر تشغيل 49993292418) و6.6-ج مكتملة (كومِيت `e43298b` — استهلاك Theme.StyleInput عبر النوافذ التحريرية الكلاسيكية الثمانية عشر: 49 صندوق نص + 10 قوائم + مُصنِعا FrmEmployeeEdit = 59 استدعاء، +116/−0، CI أخضر تشغيل 49994745632) و6.6-د مكتملة (كومِيت `9c563c8` — استهلاك Theme.StyleFieldLabel على 81 تسمية توضيح + مساعدان = 83 استدعاء عبر الثمانية عشر، مع استثناء 15 شارة حالة/تلميح/قيمة ديناميكية ذات تعيينات لون مقصودة، CI أخضر تشغيل 49995737885) و6.6-هـ مكتملة (كومِيت `935b9e6` — توازن لوحة المفاتيح عبر الـ18: ‏AcceptButton لخمس نوافذ وCancelButton لـ FrmShiftEdit، +8/−0، CI أخضر تشغيل 49999723049) — 6.7 البحوث والفلاتر بدأت: 6.7-أ مكتملة (كومِيت `c20699b` — توحيد «Enter للتطبيق» على حقول الفلترة النصية عبر 14 شاشة قوائم: 15 توصيلة KeyDown بنمط FrmEmployees المرجعي، +136/−0، CI أخضر تشغيل 50030779505) — 6.7 البحوث والفلاتر مكتملة (وحدة واحدة 6.7-أ: نطاق «العداد يعكس الفلتر» متحقق سلفًا عبر 6.5 وتأكدت تصلياته على مسار Enter الجديد في الأربع عشر شاشة) — 6.8 الاستجابة والأداء بدأت: 6.8-أ مكتملة (كومِيت `064da88` — تحميل الجدول الشهري FrmMonthlySchedule خارج UI Thread: ThreadPool + BeginInvoke ApplyMonthData بنمط FrmDashboard 6.4 حرفيًا، +109/−31، CI أخضر تشغيل 50036535248) و6.8-ب مكتملة (كومِيت `eaee17f` — بحث FrmLeaves خارج UI Thread: ThreadPool + BeginInvoke ApplyRows مع تجميع التحميلات المعلّقة لقوائم الفلترة التلقائية حتى يفوز الفلتر الأحدث، +129/−40، CI أخضر تشغيل 50038345580) — نطاق 6.5 القائمي اكتمل بلا نماذج قوائم متبقية — 6.8-ج-الوثائق مكتملة (كومِيت `4a598bc` على PR #4): قسم «الواقع المنفَّذ (6.2–6.8)» أُلحق بـ UI_DESIGN_SPEC (+53) وNAVIGATION_MAP (+48) وWORKSPACE_BEHAVIOR (+33) بإلحاق بايتي صرف يحفظ الـblueprint والحالة البايتية لكل ملف (بلا BOM كما كانت) — **المرحلة الثانية مكتملة كاملة (6.2–6.8 + المخرجات الثلاثة)؛ التأجيلات الموثّقة (تعميم RunBusy وتوسيع async لبقية الشاشات المحروسة) واختبارات G5 البيئية معلّقة عند المالك** | `UI_IMPLEMENTATION_ROADMAP.md` مراحل 1–5، `UI_DESIGN_SPEC.md`، `NAVIGATION_MAP.md`، `WORKSPACE_BEHAVIOR.md` |
| 3 | شؤون العاملين | **مكتملة كاملة (2026-12-17) بكل وحداتها الثلاث بموافقات المالك الصريحة** — P3a/P3b/P3c منفَّذة سلفًا + 3-أ عمود المسمى الوظيفي (`b5b0051`) + 3-ب مؤجلات ENT4b داخل ملف الموظف (`152ac9e`) + 3-ج بحث تواريخ التعيين (`6a31a9d` — توسيع `EmployeeSearchFilter` عبر Entities/DAL/UI، CI أخضر 155/155 للكل)؛ اختبارات G5 البيئية المتراكمة معلّقة عند المالك | `CHANGELOG_REFACTORING.md` + §1-ج أدناه |
| 4 | الجداول والورديات | **مكتملة كاملة (2026-12-17) — الوحدة وظيفيًا كاملة منذ ENT2/RosterCore؛ 4-أ حُسِم بموافقة المالك «1» بالإبقاء على `Schedule.RotationManage` ونُفِّذا 4-ب/4-ج توثيقيًا** — توثيق الشاشات في `SCREEN_DOCS/SHIFTS_SCHEDULES.md`؛ توسيع async لـ FrmScheduleChanges وFrmEmployeeSchedule ما زال مؤجَّلًا بقرار المالك (§1-د) | §1-د أدناه + `FEATURE_GAPS.md` §2 |
| 5 | الحضور | **مكتملة كاملة (2026-12-17) — الوحدة وظيفيًا كاملة ولا فجوة وظيفية؛ 5-أ/5-ب منفّذان توثيقيًا — توثيق الشاشات في `SCREEN_DOCS/ATTENDANCE.md`** | §1-هـ أدناه |
| 6 | الإجازات | **مكتملة كاملة (2026-12-17) — مسح موثّق + توثيق الشاشات العشرين (6-أ، كومِيت `cc11e78`) وإغلاق القسم (6-ب) على PR #4؛ لا تعديل كود (§1-و)** | §1-و أدناه |
| 7 | المعاملات (المأاموريات، الإضافي، الجزاءات) | **مكتملة كاملة (2026-12-17)** — مسح موثّق + توثيق الشاشات (7-أ: TRANSACTIONS.md، كومِيتا `6b29f8c`+`2dc27df`) وإغلاق القسم (7-ب، هذا الكومِيت)؛ لا تعديل كود؛ لا فجوة وظيفية أو جردية (§1-ز) | §1-ز أدناه |
| 8 | الوحدات (إطار التطبيق والرئيسية والهيكل التنظيمي وإدارة النظام) | **مكتملة (2026-12-17)** — التوثيق 8-أ منجز: `Docs/SCREEN_DOCS/SYSTEM.md` للعشرين شاشة/5859 سطرًا (17 قسمًا، 3 عائلات دمج، بلا BOM) من الكود الحرفي `7cfc11b`؛ و8-ب: هذا الصف مرفوع و§1-ح مُغلقة | §1-ح أدناه |
| 9 | الأمن | **مكتملة (2026-12-17)** — التوثيق 9-أ منجز: `Docs/SCREEN_DOCS/SECURITY.md` للثماني شاشات/1917 سطرًا (6 أقسام، عائلتا دمج، بلا BOM) من الكود الحرفي `7cfc11b` بكومِيت `7231894`؛ و9-ب: هذا الصف مقسوم عن «10–12» و§1-ط مُغلقة | §1-ط أدناه |
| 10 | التقارير | **مكتملة (2026-12-17)** — التوثيق 10-أ منجز: `Docs/SCREEN_DOCS/REPORTS.md` للشاشتين/1368 سطرًا (قسمان مستقلان: FrmReports وFrmPrintSettings، بلا BOM، FrmPreviewHost خارج النطاق DEBUG) من الكود الحرفي `7cfc11b` بكومِيت `f4a7777`؛ و10-ب: هذا الصف مقسوم عن «11–12» و§1-ي مُغلقة | §1-ي أدناه |
| 11–12 | النسخ/التثبيت، الاختبارات، التسليم | قائمة — لم تبدأ | محركات قائمة يجب اختبارها قبل أي تعديل (المبدأ السادس) |

## 1. المرحلة الأولى — البنود القابلة للتنفيذ في هذه البيئة

| البند | النطاق | قيد القبول |
|---|---|---|
| 5.1 فصل المسارات | `Program Files\` للبرنامج فقط؛ البيانات في `%ProgramData%\MGO.HR\` (Database/Configuration/Logs/Backups/Temporary) — مسارات قابلة للتهيئة، لا افتراض كتابة داخل Program Files | بناء أخضر + اختبارات 154 سليمة + توثيق خطة الترحيل للتركيبات القائمة (لا فقد بيانات: القراءة من الموقع القديم عند وجوده — Backward Compatibility) |
| 5.3 حماية الإعدادات | **مكتملة (قرار موثّق — 2026-12-15):** فحص `HR.DAL/Providers/ProtectedConfig.cs` أثبت أن أسرار الاتصال تُشفَّر DPAPI بنطاق **CurrentUser** — إعدادات قاعدة البيانات **خاصة بمستخدم Windows** على الجهاز، لا مشتركة بين المستخدمين. قرارنا: **إبقاء CurrentUser** (المبدأ الخامس: المستخدم الأقل صلاحية — LocalMachine يسمح لأي مستخدم محلي منخفض الصلاحية بفك تشفير سر الاتصال نفسه). سيناريو الجهاز المشترك: كل مستخدم Windows يضبط الإعدادات مرة واحدة (أو ينسخها المسؤول لكل حساب)، ولا كلمة مرور نصًا واضحًا على القرص إطلاقًا (فحص الكود: Protect/Unprotect يمران بـProtectedData فقط، والمسار يمر بـDatabaseConfigurationStore بلا تخزين واضح). **لا تغيير سلوك دون موافقة جديدة** — لو طلب الملك مشاركة الإعدادات بين مستخدمي الجهاز فهذا قرار أمني مستقبلي يتطلب LocalMachine + مراجعة ACL للمجلد | قرار موثّق هنا + `SECURITY_REVIEW.md` |
| 5.4 توحيد الأخطاء | **مكتملة (2026-12-15، كومِيت `e59ab86` على PR #1):** مسح آلي لكل catch في النظام + قراءة فردية — إبقاء المقصود (Logger/QueryMonitor، rollback-rethrow، سباقات الإدراج المكرر بالتصميم، best-effort anti-tamper)، وإضافة `Logger.LogError` للـ11 موقعًا التي تخفي الفشل بلا أثر تشخيصي (AlertsBLL ×8، Cleanup ×2، FrmApprovals.LoadSource). بدون تغيير سلوك نجاح/فشل | CI أخضر + توثيق في CHANGELOG_REFACTORING |
| 5.5 اختلافات SQL بين المحركين | **مكتملة (مسح موثق — 2026-12-15):** مسح آلي كامل لنصوص SQL في HR.DAL — **صفر دوال Jet-only مستخدمة** (لا IIf/Nz/Date*/Format/Left/Mid/BETWEEN/CASE/UNION/`&`)؛ كل الأنماط المستخدمة (أقواس، ?→@pN، @@IDENTITY كأمر مستقل→LASTVAL، Now()، True/False، TOP ديناميكي→LIMIT، LIKE %، JOIN مقوّس) مغطاة بالمترجم ومحمية بالفشل الصوتي + اختبارات DB29–DB36. **3 فروق دلالية صامتة** (حساسية حالة الأحرف في `=` وLIKE، وترتيب Collation العربي) موثقة كقرار مالك بلا تغيير سلوك — التفاصيل في `DATABASE_COMPATIBILITY.md` §8 | التوثيق في DATABASE_COMPATIBILITY.md §8 |
| 5.2 معالج أول تشغيل | **مكتملة (2026-12-16، كومِيت `b22a6bf` على PR #1):** فحص القائمة أثبت أغلبها موجود سلفًا (اختيار المحركين، اختبار الاتصال قبل الحفظ، الإنشاء، التهيئة، الترقيات، الحفظ DPAPI). الفجوة الوحيدة «التحقق من سلامة التثبيت» نُفّذت: `DatabaseSetupBLL.VerifyInstallation` (وجود القاعدة → اكتمال CoreTables → قراءة سجل SchemaVersion برسائل عربية مفصلة) + تشغيل تلقائي بعد التهيئة الناجحة في المعالج + اختبار DB26. «التحقق من الصلاحيات» موثق أمينًا: الاتصال يتحقق من بيانات الاعتماد والإنشاء/التهيئة من صلاحيات DDL؛ الفحص الاستباقي المنفصل خيار مستقبلي دون تغيير العقد | CI أخضر 155/155 (run 49735033670) + CHANGELOG_REFACTORING |

## 1-ب. المرحلة الثانية — Modern Enterprise UI (بدأت بموافقة المالك)

| البند | الحالة والدليل | بوابة القبول |
|---|---|---|
| 6.2 نظام التصميم الموحد (Theme.cs) | **مكتملة (2026-12-16، كومِيت `82c3515` على PR #1):** طبقة إضافية بحتة — سلّم طباعة ومسافات، أسطح وحدود، أنماط أزرار/بطاقات/تبويبات/حقول، ShowWarn؛ الربط الداخلي مطابق بايت-ببايت (StyleHeader→HeaderHeight، Apply→BodyFont، StyleGrid→GridFont، حالة الفراغ→MutedTextColor+SectionFont) — صفر تغيير سلوك لـ88 نافذة Apply | CI أخضر (run 49736174719) + CHANGELOG_REFACTORING |
| 6.3 إعادة تصميم FrmMain | **مكتملة (2026-12-16، كومِيتا `6e3ca73`+`279957f` على PR #1):** إخفاء العناصر غير المصرّح بها كليًا (متطلب 6.3 الصريح — الفرض يبقى في BLL) مع إخفاء المجموعات الفارغة وتصفير اختصاراتها، شعار النظام في الشريط العلوي + وصول سريع للتنبيهات، شريط حالة مكتملاً (المحرك عبر DatabaseBLL.ActiveEngineName، حالة الاتصال مشتقة من دورة التحديث 60 ثانية، الساعة)، الدور الوظيفي عبر UserBLL.CurrentRoleDisplayName (قراءة ذاتية). العقود محفوظة: معرفات NavItem/الصلاحيات/الاختصارات/OpenModule/التبويبات/المؤقّت | CI أخضر 155/155 (run 49737664435) + CHANGELOG_REFACTORING؛ مراجعة RTL بصرية يدوية (G5) معلقة عند المالك |
| 6.4 لوحة المعلومات (Dashboard) | **مكتملة (2026-12-16، كومِيت `b1829bd` على PR #1):** ثلاث بطائق KPI حقيقية جديدة — «الموظفون النشطون» عبر `EmployeeDAL.CountByStatus()` الجديدة (GROUP BY Status)، «على رأس العمل اليوم» عبر استعلام يوم واحد، «في إجازة اليوم» عبر دلالة التداخل الموثّقة؛ ورسمان جديدان — «توزيع الموظفين حسب الحالة» و«أيام الحضور حسب اليوم» (من الصفوف المحمّلة سلفًا بلا استعلام إضافي، بحد `MaxDailyPoints=31` الصادق). **التحميل خارج UI Thread** (البند الصريح): ThreadPool + BeginInvoke إلى ApplyDashboardData مع حراسة إعادة الدخول ونفاد النموذج — C#5 حرفيًا. صفر أرقام وهمية؛ «الطلبات المعلّقة» بقرار المالك تبقى في شريط التنبيهات (عرض فردي + تنّقل). استهلاك 6.2: Theme.StyleCard على كافة البطائق + StatusInfo. العقود محفوظة: Build/Summary/المؤقّت/الجداول/سياسة الاستثناءات | CI أخضر 155/155 (run 49742615594) + CHANGELOG_REFACTORING؛ مراجعة RTL بصرية يدوية (G5) للشبكات الجديدة معلقة عند المالك |
| 6.5 توحيد شاشات القوائم — الوحدة الأولى (6.5-أ) | **مكتملة جزئيًا (2026-12-16، كومِيت `10151f3` على PR #1):** ملف مشترك جديد `HR.UI/UI/ListScreens.cs` (بلا تعديل csproj — تجميع glob، C#5 حرفي، صفر مراجع جديدة) يوفر عداد النتائج («N سجل» بلون MutedTextColor/SmallFont) ورسالة عدم وجود البيانات الموحدة (نمط FrmApprovals/FrmDashboard المُثبت: Dock=Fill + تبديل Visible متبادل). طُبِّق على خمس شاشات قوائم أساسية: FrmShifts وFrmLeaveTypes وFrmUsers وFrmDevices وFrmPublicHolidays مع الحفاظ حرفيًا على Reload/BindGrid/الإجراءات/الصلاحيات. كل رقم من الشبكة المرتبطة فعليًا — صفر أرقام وهمية. الدفعات اللاحقة: 6.5-ب (مكتملة — كومِيت `bc686d3`: FrmMissions وFrmOvertime وFrmPenalties وFrmLongLeaves وFrmRoles، CI أخضر تشغيل 49774003348، FrmSickCycles مؤجلة بشبكتينها لوحدة مستقلة) و6.5-ج (مكتملة — كومِيت `1937010`: FrmLongLeaveTypes وFrmFiscalYears وFrmLoginHistory وFrmAuditLog وFrmRotationTemplates، CI أخضر تشغيل 49812215717) و6.5-د (مكتملة — كومِيت `785af9d`: FrmLeaveLedger وFrmLeavePermissions وFrmAttendanceExceptions وFrmAdjustments وFrmPartTime) و6.5-هـ (مكتملة — كومِيت `49d424e`: الشاشتان ذواتا الشبكتين المؤجلتان FrmSickCycles وFrmLeaveBalances — عداد فقط على `_gridCycles` لأن وسم `_lblCycleStatus` القائم يغطي الفراغ برسالة نطاق مخصصة، وعداد موضعي بإحداثية `Point(390, 492)` على `_gridBalance` لتفادي تصادم التخطيط المطلق ومحرر الحصة، مع تحديث العداد الصادق على مسار العودة المبكر `_employeeId <= 0` في كلتيهما، CI أخضر تشغيل 49815643272) و6.5-و (مكتملة — كومِيت `9413a0c`: FrmAlerts وFrmMonthLocks وFrmEmployeeFiles وFrmArchive عداد+فراغ، FrmApprovals عداد فقط لأنها تملك طبقة فراغ خاصة؛ استبعادات: FrmFingerprintLogs وFrmDeviceUsers لأنهما تملكان عدادات أغنى خاصة، FrmFingerprintImport معالج استيراد يؤجل لـ 6.6، CI أخضر تشغيل 49897550497) و6.5-ز (مكتملة — كومِيت `f9f265c`: FrmCarryForward وFrmDbTables عداد+فراغ، FrmEmployeeSchedule عداح فقط لأن شبكته الشهرية لا تكون فارغة أبدًا؛ استبعادات: FrmDbTableData وFrmAttendanceCalc لعدادات أغنى قائمة، FrmBackupRestore وFrmDbStructure شبكتان تؤجلان، FrmSettings بلا شبكة، CI أخضر تشغيل 49898880790) و6.5-ح (مكتملة — كومِيت `c1b6565`: FrmBackupRestore عداد+فراغ للشبكة الأساسية لملفات النسخ فقط وشبكة السجل `_gridLog` بلا عداد حسب سابقة الشاشات ذواتي الشبكتين، وFrmDbStructure عدادان موضعيان بلا طبقات فراغ، CI أخضر تشغيل 49900326606) و6.5-ط (مكتملة — كومِيت `efba893`: FrmLookupManager وFrmLeavePolicies عداد+فراغ، FrmEmployeeHistory وFrmBalanceEntry عداد فقط لأنهما تملكان رسالة فراغ حوارية خاصة محفوظة — القاعدة المستقرّة: أي آلية فراغ خاصة = عداد فقط، CI أخضر تشغيل 49902083300) و6.5-ث (مكتملة — كومِيت `a282661`: FrmLeaves وFrmEmployees عداد+فراغ كامل — الشاشتان الأساسيتان ذواتا البحث الموسّع، وFrmEmployees على مساري `BindGrid` مع عداد صادق مع الترقيم `_btnMore`، CI أخضر تشغيل 49902895943) و6.5-ج (مكتملة — كومِيت `4b5ee09`: FrmScheduleChanges عداد+فراغ؛ استبعادات موثّقة: FrmPermissions ماتريكس صناديق فوق كتالوج ثابت، FrmDbInfo حقائق ثابتة + سجل تشغيلي — لا قائمة نتائج مفلترة، CI أخضر تشغيل 49904932923) و6.5-د الثانية (مكتملة — كومِيت `f87b704`: FrmReports عداد+فراغ على مساري `RenderReport` مع عداد يدخل صف الإجمالي بصدق؛ تأجيلان موثّقان ← 6.6: FrmPrintSettings وFrmRotationTemplateEdit التحريريان، CI أخضر تشغيل 49906593447) و6.5-و (مكتملة — كومِيت `f7bb528`: عائلة FrmMonthlySchedule ذات الأجزاء الأربعة — عداد+فراغ كاملان في الجزئي الرئيسي: `LoadMonth` لا يرمي عند خواء كشف الموظفين النشطين (قسم/قسم فرعي بلا موظفين) ولا آلية فراغ قائمة (`_lblState` لافتة القفل و`_lblApproval` الاعتماد)؛ التحديث بعد `BindGrid()` المستدعى الوحيد في العائلة فيغطي كل مسارات التحميل؛ الجزئيات Grid/Editing/Approval بلا لمس موثق، CI أخضر تشغيل 49910550868) و6.5-هـ الثاني (مكتملة — كومِيت `c078a84`: FrmEmployeeFile الوحدة الكبرى الأخيرة — مركز ملفات الموظف 10 شبكات عبر 7 تبويبات: طبقات فراغ لكل الشبكات العشر برسائل تسمي القسم والموظف، وعداد واحد فقط لقسم الحضور لكونه القسم الوحيد ذا فلتر مستخدم حقيقي (سنة/شهر + زر عرض) وفق قاعدة «العداد يتبع الفلتر»؛ أشرطة `_err*` السبع أشرطة أخطاء لا فراغ فبقيت كما هي؛ نقاط التحديث في نهاية كل مسار تحميل من الشبكة الحية، CI أخضر تشغيل 49982910710)، وبهذا يكتمل نطاق 6.5 للشاشات القائمة — المتبقي استبعادات/تأجيلات موثقة فقط (FrmFingerprintImport وFrmPrintSettings وFrmRotationTemplateEdit → 6.6) بلا نماذج قوائم متبقية. افتتاح 6.6: 6.6-أ (مكتملة — كومِيت `f23c035`: توحيد أزرار الحوار عبر النوافذ التحريرية الكلاسيكية الستة عشر — `StylePrimaryButton` للحفظ/الموافقة و`StyleSecondaryButton` للإلغاء مع ارتفاع قياسي 34، إدراج الاستدعاء نهاية كتلة الخصائص ليغلب `Size`، FrmSettingEdit ارتفاع العميل 210→216 لتجنب قصّ الزر، بوابات كل-أو-لا-شيء التقطت إلغاء FrmPolicyVersionEdit عبر خاصية `CancelButton`، CI أخضر تشغيل 49992520742) 6.6-ب (مكتملة — كومِيت `7aca857`: إكمال نطاق أزرار الحوار في النافذتين غير الكلاسيكيتين من المسح العشرين — FrmEmployeeEdit (النافذة الكبرى 867 سطرًا): حفظ أوليّ وإلغاء ثانوي في شريط أسفل ثابت بلا قصّ (8+34=42 ≤ 48)، وFrmRotationTemplateEdit: حفظ أوليّ وإلغاء ثانوي بلا قصّ (430+34=464 ≤ 480)؛ الأزرار المساعدة (اختيار/إزالة الصورة، إضافة/حذف صف) تُركت عمدًا بلا تنسيق تبعًا لاتفاقية أشرطة الأدوات، CI أخضر تشغيل 49993292418) 6.6-ج (مكتملة — كومِيت `e43298b`: استهلاك `Theme.StyleInput` عبر النوافذ التحريرية الكلاسيكية الثمانية عشر — سطر بعد كل تصريح TextBox/ComboBox (49+10) واستدعائين داخل مُصنِعي FieldBox/FieldCombo في FrmEmployeeEdit = 59 استدعاء، حارس متحقّق: صفر Font/ForeColor لاحق قابل للأطعانة، DateTimePicker/NumericUpDown/CheckBox خارج عقد StyleInput، وتسميات الحقول StyleFieldLabel مؤجلة لوحدة قائمة بقاعدة استثناء شارات الحالة، CI أخضر تشغيل 49994745632) 6.6-د (مكتملة — كومِيت `9c563c8`: استهلاك `Theme.StyleFieldLabel` على تسميات التوضيح الخالصة في النوافذ التحريرية الثمانية عشر — 81 مباشرة + مساعدا FieldLabel/RatioInput = 83 استدعاء، قاعدة «تسميات التوضيح فقط» استثنت 15 شارة حالة/تلميح/قيمة ديناميكية ذات تعيينات لون مقصودة، CI أخضر تشغيل 49995737885) 6.6-هـ (مكتملة — كومِيت `935b9e6`: توازن لوحة المفاتيح — ‏`AcceptButton = btnOk` لخمس نوافذ كانت بلاه و`CancelButton` لـ FrmShiftEdit الوحيدة بلاه، Enter داخل الشبكة يستهلكه الشبكة وفق عقد WinForms، +8/−0، CI أخضر تشغيل 49999723049). 6.7-أ (مكتملة — كومِيت `c20699b`: توحيد «Enter للتطبيق» على حقول الفلترة النصية في 14 شاشة قوائم كانت تقرأ الفلتر عند الزر فقط — 15 توصيلة KeyDown تستدعي نفس دالة الزر الشقي (Reload/LoadPeriods/LoadEmployees/LoadBalances) مع Handled/SuppressKeyPress مطابقة حرفية للنمط المرجعي؛ استثناءات مقصودة: FrmAttendanceCalc (الحقل مدخل تشغيل ثقيل لا فلتر قائمة) وFrmEmployeeFiles (مدخلات إضافة مرفق لا فلاتر)؛ النص الغامض يرمي BusinessException تعالجها كتل catch القائمة، +136/−0، CI أخضر تشغيل 50030779505) 6.8-أ (مكتملة — كومِيت `064da88`: تحميل الجدول الشهري خارج UI Thread — قراءات BLL الثلاث على ThreadPool في حامل MonthLoad والتطبيق عبر BeginInvoke ← ApplyMonthData بنمط FrmDashboard 6.4 حرفياً؛ سياسة الاستثناءات وسجل العطلات والعداد/الفراغ/ReadOnly محفوظة بيت-ببايت؛ حارس _loadingMonth وحراسا IsDisposed وcatch(ObjectDisposedException)؛ ملاحظة سباق صادقة لـ G5: الواجهة مستجيبة أثناء التحميل فقدانًا لتجمدها السابق، +109/−31، CI أخضر تشغيل 50036535248) 6.8-ب (مكتملة — كومِيت `eaee17f`: بحث FrmLeaves خارج UI Thread — التقاط الفلاتر يبقى على UI Thread داخل سياسة الاستثناءات وLeaveBLL.Search (محدود 1000 صف) على ThreadPool في حامل LeavesLoad والربط عبر BeginInvoke ← ApplyRows بنمط FrmDashboard 6.4 حرفياً؛ إعادة دخول بتجميع _loadingRows/_pendingReload لأن قوائم الفلترة تعيد التحميل تلقائيًا ويجب أن يفوز الفلتر الأحدث دون ترك شبكة قديمة، +129/−40، CI أخضر تشغيل 50038345580) 6.8-ج-الوثائق (مكتملة — كومِيت `4a598bc` على PR #4: تسليم مخرجات المرحلة الثانية — قسم «الواقع المنفَّذ (6.2–6.8)» أُلحق بالوثائق الثلاث UI_DESIGN_SPEC (+53، §7: رموز Theme.cs الفعلية، سُلَّم الأحجام، ListScreens، نمط 6.6، نمط async الثلاثي) وNAVIGATION_MAP (+48، §3: الجماعات الثماني بـCtrl+1..8، **الانحراف المقصود**: HideUnauthorizedAndEmpty إخفاء كلي بدل «ظاهر معطل»، شريط الحالة السبعي) وWORKSPACE_BEHAVIOR (+33، §5: async الثلاثي، ملاحظة السباق الصادقة لـG5، RunBusy متزامن — تأجيل موثق) بإلحاق بايتي صرُ يحفظ الـblueprint وبدون BOM كما كانت الملفات — **وبهذا تكتمل المرحلة الثانية كاملة**) **تنبيه دمج:** master تقدّم بكومِيتات المالك دون لمس ملفات 6.5 المعدلة وفق الفحص — الدمج النهائي قرار المالك | CHANGELOG_REFACTORING؛ مراجعة RTL بصرية يدوية (G5) معلقة عند المالك |

## 1-ج. المرحلة الثالثة — شؤون العاملين (بدأت بموافقة المالك)

| الوحدة | النطاق | الحالة |
|---|---|---|
| 3-أ | عمود «المسمى الوظيفي» في شبكة FrmEmployees — من التغييرات المقترحة الموثقة غير المشطوبة في `SCREEN_DOCS/EMPLOYEES.md` §16 | **مكتملة (2026-12-17، كومِيت `b5b0051` على PR #1):** UI-only صافٍ — حل `JobTitleId → TitleName` في الذاكرة داخل `LoadLookups` القائمة (صفر استدعاء BLL جديد)، عمود c4 بعد «القسم» مع إزاحة الأعمدة اللاحقة وتلوين الحالة إلى `Cells[6]`، أوزان FillWeight موزونة 9/22/13/15/15/10/9/7 (مجموع 100)؛ +24/−12 ملف واحد؛ C#5 حرفيًا، لا csproj، لا قواعد عمل، لا مفاتيح صلاحية جديدة؛ CI أخضر 155/155 (تشغيل 50050036317)؛ التوثيق المزدوج: قسم 3-أ في `CHANGELOG_REFACTORING.md` (كومِيت `709a5f7` على فرع الكود، CI أخضر تشغيل 50050780970) — «ما لم يُختبر» موثق بصدق: مراجعة RTL بصرية (G5) للعمود الجديد معلقة عند المالك، والموظف صاحب المسمى المعطل يعرض خلية فارغة مطابق سلوك اسم القسم القائم |
| 3-ب | مؤجلات ENT4b الثلاثة داخل ملف الموظف: `Theme.BuildSummaryCard` (بند UI_DESIGN_SPEC المفقود)، بطاقات الملخص الأربع تحت الترويسة (الحالة/القسم/المسمى/تاريخ التعيين — صفر استدعاء BLL جديد)، أزرار توجيه MDI (emphistory/monthly/empschedule) عبر `FrmMain.OpenModule` بمفاتيح NavItems نفسها، عارض الجدول الشهري القراءة-فقط داخل «دوام» بتحميل عند الطلب و`ScheduleBLL.LoadMonth` وبوابة AnyOf(Schedule.Edit/Approve/Unlock) | **مكتملة (2026-12-17، كومِيت `152ac9e` على PR #1 بموافقة المالك الصريحة «نفذ المؤجل»):** +331/−1 ملفان (`Theme.cs`/`FrmEmployeeFile.cs`)؛ C#5 حرفيًا، لا مفاتيح صلاحية جديدة، لا csproj، BOM محفوظ للملفين؛ CI أخضر 155/155 (تشغيل 50056658691)؛ التوثيق المزدوج: قسم 3-ب في `CHANGELOG_REFACTORING.md` (كومِيت `6b5e2b8`، CI أخضر تشغيل 50057133448) — «ما لم يُختبر» موثق بصدق: مراجعة RTL بصرية (G5) معلقة عند المالك، سلسلة Owner في OpenMdiModule تحقق ساكن ولم تُمرَّر حية، التوجيه يفتح الشاشة فقط ولا يُسبق اختيار الموظف (موثق بالتصميم) |
| 3-ج | بحث تواريخ التعيين في شاشة الموظفين — توسيع `EmployeeSearchFilter` بـ`HireDateFrom`/`HireDateTo` (DateTime?) في Entities، شرطان مشروطان `AND HireDate >= ?`/`<= ?` بمعاملات `Db.PDate` في EmployeeDAL.Search بين كتلتي JobTitleId وStatus (ترتيب العلامات الموضعية مثبّت بفحص)، وحقلا DateTimePicker بنمط FrmLeaves (الافتراضي Checked=false = نتائج أولية مطابقة) مع التقاط `Checked ? Value.Date : null` في FrmEmployees.Search وشريط أدوات 46→88 مع WrapContents مطابق FrmLeaves | **مكتملة (2026-12-17، كومِيت `6a31a9d` على PR #1 بموافقة المالك الصريحة «1»):** +54/−2 ثلاثة ملفات (Entities/DAL/UI)، صفر BLL بالتصميم (BLL يمرّر الفلتر كما هو)؛ فلتر عرض فقط بلا تغيير قواعد عمل؛ C#5 حريفًا، لا csproj، لا مفاتيح صلاحية جديدة، ملفات بلا BOM كما كانت؛ CI أخضر 155/155 (تشغيل 50086107016)؛ التوثيق المزدوج: قسم 3-ج في `CHANGELOG_REFACTORING.md` (كومِيت `7cfc11b`، CI أخضر تشغيل 50087310207) — «ما لم يُختبر» موثّق بصدق: البناء عبر CI فقط، وسلوك الفلتر على بيانات حية Jet/Npgsql ومراجعة RTL للشريط = G5 معلّقة عند المالك |

## 1-د. المرحلة الرابعة — الجداول والورديات (مُغلَقة 2026-12-17 — حُسِم القرار 4-أ ونُفِّذ 4-ب/4-ج توثيقيًا على PR #4)

**المصدر الموثق:** أمر «تابع» (2026-12-17) بعد إغلاق المرحلة الثالثة. هذا القسم = مسح قرائي موثّق بلا تعديل كود — لا تنفيذ لأي بند من البنود أدناه دون موافقة صريحة.

**الإغلاق (2026-12-17):** وافق المالك على تنفيذ البنود التوثيقية («نفذ المؤجل ثم تابع»)، ثم اختار الخيار «1» في القرار 4-أ: **الإبقاء على `Schedule.RotationManage`** كما هو — صفر كود (المنفّذ منذ ENT2 في `RotationTemplateBLL.ManagePermission` + NavItem rottemplates + مصفوفة Permissions على المحرّكين، مختبر ضمن بوابة 155، وأقل إمتيازًا). نُفِّذ 4-ب (كومِيت `f1d29ad` على PR #4): `SCREEN_DOCS/SHIFTS_SCHEDULES.md` — 10 أقسام بجدول 16 عنصرًا لكل شاشة من الكود الحرفي، بلا BOM. 4-ج هو هذا الكومِيت: رفع صف المرحلة 4 في الجدول العام وإغلاق هذا القسم وإغلاق `FEATURE_GAPS.md` §2 توثيقيًا. البنود أدناه محفوظة كسجل المسح بحالتها النهائية.

**الواقع المُثبّت من الكود والجرد:**

| # | الحقيقة | الدليل |
|---|---------|--------|
| 1 | الوحدة وظيفيًا كاملة في الجرد (كل شاشاتها [م]): الورديات، الجدول الشهري (توزيع/حفظ/اعتماد/رفض + نسخ يوم/أسبوع/صف/شهر سابق + ملء تلقائي)، تعديل جدول موظف، طلبات تعديل بعد الاعتماد بشرط توازن الساعات، أقفال الأشهر، قوالب الدوران وتطبيقها، العطلات الرسمية | `ENTERPRISE_FEATURE_INVENTORY.md` §«الجداول والورديات» (الأسطر 40–53) |
| 2 | معايير المرحلة الثانية مطبقة سلفًا على شاشات الوحدة: التوحيد 6.5 (FrmShifts وFrmPublicHolidays في 6.5-أ؛ FrmRotationTemplates في 6.5-ج؛ عائلة FrmMonthlySchedule وFrmMonthLocks في 6.5-و؛ FrmScheduleChanges في 6.5-ج الثانية) والتحريريات 6.6 (FrmShiftEdit وFrmRotationTemplateEdit في 6.6-أ/ب/هـ) والأداء 6.8-أ (تحميل الجدول الشهري خارج UI Thread) | صفوف 6.5/6.6/6.8 في الخارطة و`CHANGELOG_REFACTORING.md` |
| 3 | لا فجوة وظيفية موثّقة في الوحدة: صفر TODO/FIXME في ملفاتها؛ قوالب الدوران منشآ على المحرّكين مع ترحيل legacy تلقائي محمي، واختبارات SC5/SC8 مضمنة بوابة 155 | `FEATURE_GAPS.md` §2 (منفّذ في ENT2) + مسح HR.UI/UI |
| 4 | **لا SCREEN_DOCS للوحدة** — فجوة توثيقية وحيدة (الموجود وحيدهو `SCREEN_DOCS/EMPLOYEES.md`) | `git ls-tree` فرع الوثائق |
| 5 | صف المرحلة 4 في الجدول العام «جزئي (P4a/P4b)» مضلّل: P4a/P4b القديمان عدادات تنبيهات وتأكيد Demo (صفوا مصفورة إعادة التصميم القديمة) وليسا عمل جداول — المرحلة لم تُمس كوديًا حتى الآن | `CHANGELOG_REFACTORING.md` §P4a/P4b |
| 6 | **قرار معلّق منذ ENT2:** مفتاح صلاحية قوالب الدوران — المنفّذ حاليًا `Schedule.RotationManage` (في RotationTemplateBLL + NavItem + مصفوفة Permissions على المحرّكين) والبديل `Schedule.Approve` | `FEATURE_GAPS.md` §2 + `RotationTemplateBLL.cs:24` + `FrmMain.cs:214` |

**البنود المقترحة للمرحلة الرابعة (لا تنفيذ دون موافقة):**

| الوحدة | النطاق | النوع | الحالة |
|---|---|---|---|
| 4-أ | حسم قرار مفتاح قوالب الدوران: إبقاء `Schedule.RotationManage` (المنفّذ — أقل إمتياز: إدارة القوالب إعداد ليس اعتمادًا) أو التبديل إلى `Schedule.Approve` (تعديل RotationTemplateBLL + NavItem + مصفوفة Permissions) | قرار مالك (وربما كود PR #1) | **محسومة (2026-12-17، موافقة المالك «1»): الإبقاء على `Schedule.RotationManage` — صفر كود** |
| 4-ب | إنشاء `Docs/SCREEN_DOCS/SHIFTS_SCHEDULES.md` للشاشات التسع: FrmShifts/FrmShiftEdit، عائلة FrmMonthlySchedule (الأجزاء الأربعة)، FrmScheduleChanges، FrmRotationTemplates/FrmRotationTemplateEdit، FrmPublicHolidays/FrmHolidayEdit، FrmEmployeeSchedule، FrmMonthLocks — يُكتب من الكود الحرفي (نمط EMPLOYEES.md) مع مفاتيح الصلاحية الظاهرة | توثيقي — PR #4 | **مكتملة (2026-12-17، كومِيت `f1d29ad` على PR #4): الوثيقة أُنشِئت — 10 أقسام بجدول 16 عنصرًا من الكود الحرفي، بلا BOM، 29925 بايت** |
| 4-ج | رفع صف المرحلة 4 في الجدول العام وإغلاق صفوف §1-د بعد إنجاز 4-أ و4-ب (مع توثيق أي تغيير كود في CHANGELOG_REFACTORING) | توثيقي — PR #4 | **مكتملة (2026-12-17 — هذا الكومِيت): رفع صف المرحلة 4 وإغلاق §1-د وإغلاق `FEATURE_GAPS.md` §2** |
| — | (مختيار مؤجَّل بقرار المرحلة 2) توسيع التحميل غير المتزامن بنمط 6.8 لـ FrmScheduleChanges وFrmEmployeeSchedule وبقية الشاشات المحروسة | كود — PR #1 | مؤجَّل — لا يُنفّذ إلا بأمر صريح |


## 1-هـ. المرحلة الخامسة — الحضور (مُغلَقة 2026-12-17 — نُفِّذ 5-أ/5-ب)

**المصدر الموثق:** أمر «تابع» (2026-12-17) بعد إغلاق المرحلة الرابعة.

**الإغلاق (2026-12-17):** بموافقات المالك «تابع» نُفِّذ البندان توثيقيًا: 5-أ = كومِيت `33c9289` على PR #4 (إنشاء `docs/SCREEN_DOCS/ATTENDANCE.md` — 10 أقسام بجدول 16 عنصرًا من الكود الحرفي, بلا BOM, 28316 بايت), و5-ب = هذا الكومِيت (رفع صف المرحلة 5 وإغلاق هذا القسم). لم يصدر أي تغيير كود في الوحدة ولا حاجة لتوثيق في CHANGELOG_REFACTORING. هذا القسم = مسح قرائي موثّق بلا تعديل كود — لا تنفيذ لأي بند من البنود أدناه دون موافقة صريحة.

**الواقع المُثبّت من الكود والجرد:**

| # | الحقيقة | الدليل |
|---|---------|--------|
| 1 | الوحدة كاملة الوظيفة في الجرد — الشاشات الرئيسية [م] والحوارية [د]: محرك الحساب FrmAttendanceCalc (`attengine`، 368 سطرًا)، التصحيحات اليدوية FrmAdjustments + FrmAdjustmentEdit (`adjustments`، 378+340)، سجل الاستثناءات FrmAttendanceExceptions (`attexceptions`، 345)، الأجهزة FrmDevices + FrmDeviceEdit + FrmDeviceUsers (`devices`، 650+202+185)، سجل البصمات FrmFingerprintLogs + FrmManualPunch (`fplogs`، 300+162)، استيراد البصمات FrmFingerprintImport (`fpimport`، 411) | `ENTERPRISE_FEATURE_INVENTORY.md` §«الحضور والانصراف» (السطور 50–64) |
| 2 | صفر TODO/FIXME/HACK في ملفات شاشات الوحدة ومحركات BLL الثمانية (Attendance×5 + Fingerprint×3) | مسح grep على HR.UI/UI وHR.BLL |
| 3 | معايير المرحلة الثانية مطبقة سلفًا: 6.5 (FrmDevices وFrmAttendanceExceptions وFrmAdjustments في الدفعات المنفّذة مع استبعادات موثّقة لـ FrmFingerprintLogs/FrmDeviceUsers/FrmFingerprintImport/FrmAttendanceCalc)، 6.7 («Enter للتطبيق»)، والهوية `home-attendance` من P3c | `CHANGELOG_REFACTORING.md` §6.5/§6.7/§P3c |
| 4 | حواجز الصلاحيات كلها في BLL وليست في UI: AttendanceBLL RequireAny(Engine/Edit)، AttendanceAdjustmentBLL Edit للحفظ وApproveAdjust للاعتماد/الرفض، AttendanceExceptionBLL Edit، DeviceBLL Devices.Manage، FingerprintBLL Download/ReadUsers/ManualEntry/Devices.Manage، FingerprintImportBLL Fingerprint.Import | AttendanceBLL.cs:51، AttendanceAdjustmentBLL.cs:45/65/93/130، AttendanceExceptionBLL.cs:38، DeviceBLL.cs:33/43/57/71، FingerprintBLL.cs:99/148/176/195/398/458، FingerprintImportBLL.cs:141/154 |
| 5 | لا SCREEN_DOCS للوحدة (الموجود: EMPLOYEES.md وSHIFTS_SCHEDULES.md فقط) — الفجوة التوثيقية الوحيدة | `git ls-tree` فرع الوثائق |
| 6 | تشغيل المحرك عملية ثقيلة عبر Theme.RunBusy بعنوان يحمل النتائج الحقيقية؛ سجل البصمات بعداد «N / Max»؛ تنزيل البصمات خلفية بنمط BackgroundDownload | `CHANGELOG_REFACTORING.md` §6.5-ف استبعادات + FrmDevices.cs:165 |

**البنود المقترحة للمرحلة الخامسة (لا تنفيذ دون موافقة):**

| الوحدة | النطاق | النوع | الحالة |
|---|---|---|---|
| 5-أ | إنشاء `Docs/SCREEN_DOCS/ATTENDANCE.md` للشاشات: FrmAttendanceCalc، FrmAdjustments/FrmAdjustmentEdit، FrmAttendanceExceptions، FrmDevices/FrmDeviceEdit/FrmDeviceUsers، FrmFingerprintLogs/FrmManualPunch، FrmFingerprintImport — يُكتب من الكود الحرفي (نمط SHIFTS_SCHEDULES: جدول 16 عنصرًا لكل شاشة، بلا BOM) | توثيقي — PR #4 | **مكتملة (2026-12-17, كومِيت `33c9289` على PR #4): الوثيقة أُنشِئت — 10 أقسام بجدول 16 عنصرًا من الكود الحرفي, بلا BOM, 28316 بايت** |
| 5-ب | رفع صف المرحلة 5 في الجدول العام وإغلاق §1-هـ بعد إنجاز 5-أ (مع توثيق أي تغيير كود في CHANGELOG_REFACTORING إن صدر) | توثيقي — PR #4 | **مكتملة (2026-12-17 — هذا الكومِيت): رفع صف المرحلة 5 وإغلاق §1-هـ** |
| — | لا فجوة وظيفية ولا قرار صلاحيات معلّق مكتشف في الوحدة (خلاف 4-أ)؛ إن ظهر شيء أثناء كتابة 5-أ يُعرض على المالك قبل أي تنفيذ | — | — |

## 1-و. المرحلة السادسة — الإجازات (مُغلَّقة 2026-12-17 — نُفِّذ 6-أ/6-ب)

**الإغلاق (2026-12-17):** نُفِّذت الوحدتان بأمر المالك («تابع») — **6-أ** (كومِيت `cc11e78` على PR #4، CI أخضر تشغيل 50140857895 — 155/155): إنشاء `Docs/SCREEN_DOCS/LEAVES.md` (15 قسمًا تغطي 20 ملف شاشات، 41400 بايت من الكود الحرفي بلا BOM) + إضافة صف FrmSickCycles المفقود إلى جدول قسم «الإجازات والأرصدة» في `ENTERPRISE_FEATURE_INVENTORY.md`. **6-ب** (هذا الكومِيت): إغلاق هذا القسم ورفع صف المرحلة 6 في الجدول العام. لم يُعَدّل أي كود في هذه المرحلة (توثيقية بالكامل).

**المصدر الموثق:** أمر «تابع» (2026-12-17) بعد إغلاق المرحلة الخامسة. هذا القسم = مسح قرائي موثّق بلا تعديل كود — لا تنفيذ لأي بند من البنود أدناه دون موافقة صريحة.

**الواقع المُثبّت من الكود والجرد:**

| # | الحقيقة | الدليل |
|---|---------|--------|
| 1 | الوحدة كاملة الوظيفة — 20 شاشة (6379 سطرًا): 10 رئيسية [م] FrmLeaves (791)، FrmLongLeaves (515)، FrmLeavePolicies (492)، FrmLeavePermissions (358)، FrmCarryForward (355)، FrmBalanceEntry (349)، FrmPartTime (331)، FrmLongLeaveTypes (239)، FrmLeaveTypes (236)، FrmFiscalYears (186) + 9 حوارية [د] FrmLongLeaveEdit (349)، FrmLeaveEdit (341)، FrmLeaveBalances (333)، FrmLeaveLedger (284)، FrmPartTimeEdit (270)، FrmLongLeaveTypeEdit (203)، FrmLeaveTypeEdit (180)، FrmLeavePermissionEdit (168)، FrmPolicyVersionEdit (127) + FrmSickCycles (272 — طفل MDI قراءة-فقط أُنشئت في G3c) | `wc -l` + `ENTERPRISE_FEATURE_INVENTORY.md` §«الإجازات والأرصدة» (السطور 67–95) |
| 2 | صفر TODO/FIXME/HACK في الشاشات العشرين ومحركات BLL الأحدى عشر (LeaveBLL، LeaveWorkflowBLL، LeavePermissionBLL، LongLeaveBLL، SickCycleBLL، CarryForwardBLL، PartTimeBLL، EarlyReturnBLL، LeaveTypeBLL، LongLeaveTypeBLL، LeavePolicyStore) | مسح grep على HR.UI/UI وHR.BLL |
| 3 | معايير المرحلة الثانية مطبقة سلفًا: 6.5 بدفعاتها (FrmLeaves/FrmLongLeaves/FrmLeaveTypes/FrmLongLeaveTypes/FrmFiscalYears/FrmLeaveLedger/FrmLeavePermissions/FrmPartTime عدّاد+فراغ؛ FrmSickCycles/FrmLeaveBalances في 6.5-هـ؛ FrmCarryForward/FrmLeavePolicies/FrmBalanceEntry)، 6.7 «Enter للتطبيق» في FrmLeaves/FrmLongLeaves/FrmLeavePermissions، 6.8-ب بحث FrmLeaves خارج UI Thread (نمط FrmDashboard)، landing `home-leaves` من P3c، وFrmApprovals تشمل الإجازات والأذونات والعودة المبكرة | `CHANGELOG_REFACTORING.md` §6.5/§6.7/§6.8-ب/§M3/§G3c/§P3c |
| 4 | حواجز الصلاحيات كلها في BLL وليست في UI: LeaveBLL RequireAny(Leave.Create|Leaves.Approve):66 و(Leaves.Edit|Leaves.Approve):104 وLeaves.Approve:146/185/210/440 و(Leaves.Approve|Leaves.Balances):462؛ LeaveWorkflowBLL Leave.Post:90/215 وLeaves.Adjust:294 والرباعية:336؛ LeavePermissionBLL (Leaves.Permissions|Leaves.Approve):29/35؛ LongLeaveBLL Leaves.Approve:83/99/116؛ LeaveTypeBLL Org.Manage:32/51/76؛ LongLeaveTypeBLL Org.Manage:31/52/78؛ PartTimeBLL Leaves.PartTime:84/108؛ CarryForwardBLL Leaves.Adjust:156؛ EarlyReturnBLL (Leaves.EarlyReturn|Leaves.Approve):42 وLeaves.EarlyReturn:49/90؛ LeavePolicyStore Leaves.Policy:146؛ SettingsBLL مفاتيح السياسة خلف Leaves.Policy:144 | أدلّة الأسطر أعلاه |
| 5 | SickCycleBLL بلا بوابة ذاتية — وهي سليمة بنيويًا: واجهتها قراءة فقط (FrmSickCycles.cs:203/207/249/250) وكتاباتها (RegisterConsumption/ReverseConsumption) لا تُستدعى إلا من LeaveWorkflowBLL:198/276 خلف بوابة Leave.Post:90/215 — حماية انتقالية لا فجوة | grep الاستدعاءات في HR.BLL وHR.UI |
| 6 | FrmSickCycles (أُنشئت في G3c بعد الجرد) غائبة عن `ENTERPRISE_FEATURE_INVENTORY.md` (صفر مطابقات) — فجوة جرد صغيرة تُسدّ ضمن 6-أ | `grep -c FrmSickCycles` = 0 |
| 7 | لا SCREEN_DOCS للوحدة (الموجود: EMPLOYEES.md وSHIFTS_SCHEDULES.md وATTENDANCE.md فقط) — الفجوة التوثيقية الوحيدة | `git ls-tree` فرع الوثائق |

**البنود المقترحة للمرحلة السادسة (لا تنفيذ دون موافقة):**

| الوحدة | النطاق | النوع | الحالة |
|---|---|---|---|
| 6-أ | إنشاء `Docs/SCREEN_DOCS/LEAVES.md` للشاشات العشرين — يُكتب من الكود الحرفي (نمط SHIFTS_SCHEDULES/ATTENDANCE: جدول 16 عنصرًا لكل شاشة أو عائلة محرّرات مدمجة، بلا BOM) + إضافة صف FrmSickCycles إلى `ENTERPRISE_FEATURE_INVENTORY.md` §«الإجازات والأرصدة» | توثيقي — PR #4 | **مكتملة (2026-12-17، كومِيت `cc11e78` على PR #4):** LEAVES.md أُنشئت — 15 قسمًا/20 شاشة/41400 بايت من الكود الحرفي بلا BOM + صف FrmSickCycles في الجرد؛ CI أخضر تشغيل 50140857895 (155/155) |
| 6-ب | رفع صف المرحلة 6 في الجدول العام وإغلاق §1-و بعد إنجاز 6-أ (مع توثيق أي تغيير كود في CHANGELOG_REFACTORING إن صدر) | توثيقي — PR #4 | **مكتملة (هذا الكومِيت)** |
| — | لا فجوة وظيفية ولا قرار صلاحيات معلّق مكتشف في الوحدة (خلاف 4-أ)؛ إن ظهر شيء أثناء كتابة 6-أ يُعرض على المالك قبل أي تنفيذ | — | — |

---

## 1-ز. المرحلة السابعة — المعاملات: المأاموريات والإضافي والجزاءات (مُغلَقة 2026-12-17 — نُفِّذ 7-أ/7-ب)

**إغلاق القسم (2026-12-17):** وافق المالك بكلمة «تابع» فنُفِّذ 7-أ — أُنشئ `Docs/SCREEN_DOCS/TRANSACTIONS.md` (5 أقسام/5 شاشات، جدول 16 عنصرًا لكل شاشة بلا دمج عائلات وفق نص البند، المصدر فرع الكود `7cfc11b`، بلا BOM) في كومِيت `6b29f8c`، ثم صُحّحت ادعاءات العدّاد/الفراغ/Enter إلى واقع فرع الكود الحرفي في كومِيت `2dc27df` (شجرة فرع الوثائق كانت قديمة قبل إضافات 6.5/6.6/6.7 — تحقُق الحقائق يجب أن يكون عبر `git show` على فرع الكود لا الشجرة العاملة)، وCI أخضر: تشغيل `50144718265` ثم `50145628609` (Passed: 155, Failed: 0). ثم نُفِّذ 7-ب (هذا الكومِيت): رفع صف المرحلة 7 في الجدول العام وإغلاق هذا القسم. لا تعديل كود في المرحلة السابعة؛ لا شيء ظهر أثناء توثيق 7-أ يستوجب قرار صلاحيات.

**المصدر الموثق:** أمر «تابع» (2026-12-17) بعد إغلاق المرحلة السادسة. هذا القسم = مسح قرائي موثّق بلا تعديل كود — لا تنفيذ لأي بند من البنود أدناه دون موافقة صريحة. المصدر المرجعي = فرع الكود `vibe/moderntime2-phase1-audit-5a98c5` برأسه `7cfc11b`.

**الواقع المُثبّت من الكود والجرد:**

| # | الحقيقة | الدليل |
|---|---------|--------|
| 1 | الوحدة كاملة الوظيفة — 5 شاشات (1578 سطرًا): 3 رئيسية [م] FrmMissions (394) وFrmOvertime (307) وFrmPenalties (297) + 2 حوارية [د] FrmMissionEdit (287) وFrmPenaltyEdit (293) — ولا FrmOvertimeEdit: الساعات الإضافية قراءة-فقط مع اعتماد/رفض (المحرك يكتب صفوفها Source=Auto) | `wc -l` على فرع الكود `7cfc11b` |
| 2 | صفر TODO/FIXME/HACK في الشاشات الخمس وBLLs الثلاثة (MissionBLL 164 — مجلد Leaves؛ OvertimeBLL 91 وPenaltyBLL 139 — مجلد Attendance) | مسح grep |
| 3 | معايير المرحلة الثانية مطبقة سلفًا: 6.5 عدّاد+فراغ في الثلاث الرئيسية عبر ListScreens (CreateCountLabel/UpdateCount/CreateEmptyLabel/UpdateEmpty)، 6.7 «Enter للتطبيق» في حقل الموظف بثلاثتها (KeyDown مع Handled/SuppressKeyPress)، 6.6 StylePrimaryButton/StyleSecondaryButton + AcceptButton/CancelButton في الحواريتين | قراءة الشاشات الخمس |
| 4 | حواجز الصلاحيات كلها في BLL: MissionBLL Create RequireAny(Mission.Create\|Missions.Approve) وUpdate RequireAny(Missions.Edit\|Missions.Approve) وApprove/Reject Missions.Approve؛ OvertimeBLL Approve/Reject RequireAny(Overtime.Approve\|Attendance.Overtime\|Attendance.Edit)؛ PenaltyBLL Create/Update Penalties.Add وDelete RequireAny(Penalties.Delete\|Penalties.Add). ملاحظة عرض موثّقة: FrmMissions لا يعطّل زرّي إضافة/تعديل بينما يشترط BLL المفتاحين — الحماية في BLL والإخفاء عرض فقط (لا فجوة أمنية) | قراءة BLLs الثلاثة + FrmMissions |
| 5 | كل كتابة خلف MonthLockBLL.EnforceOpen: المأمورية (الإنشاء، التحديث للفترتين القديمة والجديدة، الاعتماد، الرفض)، الإضافي (GetOtDate)، الجزاء (PenaltyDate وAttDate أو PenaltyDate والقديمة عند التحديث/الحذف) | قراءة BLLs الثلاثة |
| 6 | AuditBLL.Log في كل كتابة (Mission.Create/Update/Approve/Reject، Overtime.Approve/Reject، Penalty.Create/Update/Delete) — وحذف الجزاء حذف فعلي (لا FKs) محفوظ في سجل العمليات | قراءة BLLs الثلاثة |
| 7 | حد البحث 1000 صفًا في Search الثلاث؛ قواعد الوحدة: المأمورية قاعدة 16 (الاعتماد مع IsExemptAtt يعفي أيام الحضور مع أسبقية Mission > Leave)، الإضافي قاعدة 14 (المحرك يكتب حسب Sch.OTRequiresApprove)، الجزاء قاعدة 17 (5 أنواع: إنذار/خصم/جزاء/غياب/مخالفة) | ترويسات BLLs الثلاثة وقواعد العمل الموثّقة |
| 8 | الجرد مكتمل: الشاشات الخمس كلها في §«المعاملات والإضافي والجزاءات» من `ENTERPRISE_FEATURE_INVENTORY.md` — لا فجوة جرد (خلاف 6-أ). الفجوة الوحيدة: لا SCREEN_DOCS للوحدة (الموجود: EMPLOYEES وSHIFTS_SCHEDULES وATTENDANCE وLEAVES) | grep الجرد + `ls Docs/SCREEN_DOCS` |

**البنود المقترحة للمرحلة السابعة (لا تنفيذ دون موافقة):**

| الوحدة | النطاق | النوع | الحالة |
|---|---|---|---|
| 7-أ | إنشاء `Docs/SCREEN_DOCS/TRANSACTIONS.md` للشاشات الخمس — يُكتب من الكود الحرفي (نمط LEAVES.md: جدول 16 عنصرًا لكل شاشة، المصدر فرع الكود وكومِيته، بلا BOM) — لا تعديل جرد مطلوب | توثيقي — PR #4 | **مكتملة (2026-12-17، كومِيتا `6b29f8c`+`2dc27df`):** TRANSACTIONS.md أُنشئت — 5 أقسام/5 شاشات/20398 بايت بلا BOM، جدول 16 عنصرًا لكل شاشة بلا دمج عائلات؛ الجرد لم يُعدَّل (مكتمل سلفًا)؛ CI أخضر تشغيل `50145628609` |
| 7-ب | رفع صف المرحلة 7 في الجدول العام وإغلاق §1-ز بعد إنجاز 7-أ | توثيقي — PR #4 | **مكتملة (هذا الكومِيت)** |
| — | لا فجوة وظيفية ولا قرار صلاحيات معلّق مكتشف في الوحدة (خلاف 4-أ)؛ إن ظهر شيء أثناء توثيق 7-أ يُعرض على المالك قبل التنفيذ | — | — |


## 1-ح. المرحلة الثامنة — الوحدات: إطار التطبيق والرئيسية والهيكل التنظيمي وإدارة النظام (مُغلقة — المنهج منجز 2026-12-17: SYSTEM.md `8695ef8` + رفع صف 8)

**المصدر الموثق:** أمر «تابع» (2026-12-17) بعد إغلاق المرحلة السابعة. هذا القسم = مسح قرائي موثّق بلا تعديل كود — لا تنفيذ لأي بند من البنود أدناه دون موافقة صريحة. المصدر المرجعي = فرع الكود `vibe/moderntime2-phase1-audit-5a98c5` برأسه `7cfc11b` — كل الأرقام أدناه عبر `git show` على فرع الكود لا الشجرة العاملة (درس 7-أ).

**نطاق المرحلة (محدّد بالدليل):** الشاشات غير المغطية توثيقيًا بعد مراحل 3–7 والمتبقية قبل مرحلتي الأمن (التاسعة) والتقارير (العاشرة) — **20 شاشة (5859 سطرًا) في ثلاث كتل:**

- إطار التطبيق والرئيسية (6 شاشات، 2481 سطرًا): FrmMain (1087)، FrmDashboard (775)، FrmSplash (214)، FrmAlerts (149)، FrmLogin (132)، FrmAbout (124).
- الهيكل التنظيمي (1، 574): FrmLookupManager — موجود في جرد «شؤون العاملين» لكنه بلا توثيق.
- إدارة النظام (13 شاشة، 2804 سطرًا): FrmBackupRestore (357)، FrmSettings (339)، FrmLicense (271)، FrmDbInfo (264)، FrmDbTables (239)، FrmDbTableData (218)، FrmDatabaseSetup (180)، FrmDbStructure (171)، FrmDemoData (174)، FrmDataTransfer (169)، FrmDataCleanup (159)، FrmDatabaseSettings (156)، FrmSettingEdit (107).

**خارج النطاق (لمراحل لاحقة):** الأمن FrmUsers/FrmUserEdit/FrmRoles/FrmRoleEdit/FrmPermissions/FrmLoginHistory/FrmAuditLog/FrmLogin/FrmChangePassword ← المرحلة التاسعة؛ التقارير FrmReports/FrmPrintSettings/FrmPreviewHost ← المرحلة العاشرة. المؤجلات الموثّقة من 6.8 (توسيع async لـ FrmScheduleChanges وFrmEmployeeSchedule) تبقى مؤجلة بقرار المالك ولا تدخل في هذه المرحلة دون أمر.

**الواقع المُثبّت من الكود والجرد:**

| # | الحقيقة | الدليل |
|---|---------|--------|
| 1 | النطاق كامله — 20 شاشة (5859 سطرًا) موزعة كما في الكتل الثلاث أعلاه | `git show` + `wc -l` على فرع الكود `7cfc11b` |
| 2 | صفر TODO/FIXME/HACK في العشرين شاشة وفي BLLs الوحدات المدققة أجمعًا (SettingsBLL، DatabaseBLL، BackupBLL 504 سطرًا، DeviceBLL، FingerprintBLL، FingerprintImportBLL، LicenseBLL، AlertsBLL، DataTransferBLL، DatabaseSetupBLL، DemoDataBLL) | مسح grep |
| 3 | بوابات الصلاحيات كلها في BLL: SettingsBLL «Settings.Manage»:88/99 (وديناميكية :162)؛ DatabaseBLL RequireAdmin (Settings.Manage\|Database.Manage):74 وRequireCleanup (Settings.Manage\|Database.Cleanup):79؛ BackupBLL «Backup.Execute»:50 و(Backup.Restore\|Backup.Execute):273 و(Backup.Execute\|Backup.Restore):364؛ DeviceBLL «Devices.Manage»:33/43/57/71؛ FingerprintBLL «Fingerprint.ManualEntry»:99 و«Devices.Manage»:148/398 و(Fingerprint.Download\|Devices.Manage):176/195؛ FingerprintImportBLL «Fingerprint.Import»:141/154 + RequireFeature:208؛ LicenseBLL «Settings.Manage»:234؛ DataTransferBLL (Database.Manage\|Settings.Manage):208؛ DatabaseSetupBLL (Database.Manage\|Settings.Manage):155/161؛ DemoDataBLL «Settings.Manage»:85. AlertsBLL قراءة فقط بلا بوابة (التنبيهات لا تكسر الصدفة أبدًا :206) | قراءة BLLs الأحدى عشر |
| 4 | الفجوة الوحيدة هي توثيق SCREEN_DOCS: العشرون شاشة بلا توثيق (الموجود: EMPLOYEES وSHIFTS_SCHEDULES وATTENDANCE وLEAVES وTRANSACTIONS فقط)؛ FrmLookupManager غائب عن كل وثائق SCREEN_DOCS رغم وجوده في الجرد | `ls Docs/SCREEN_DOCS` + مسح Frm* |
| 5 | الجرد مكتمل: كل شاشات النطاق موجودة في `ENTERPRISE_FEATURE_INVENTORY.md` (إطار التطبيق، الرئيسية، شؤون العاملين org، إدارة النظام) — لا فجوة جرد (خلاف 6-أ) | أقسام الجرد |
| 6 | معايير المرحلة الثانية مطبقة سلفًا في معظم النطاق: 6.5 عدّاد/فراغ في FrmDevices وFrmAlerts وFrmLookupManager وFrmMonthLocks وFrmEmployeeFiles وFrmArchive وFrmDbTables وFrmBackupRestore (وFrmDbStructure عدّادان) مع استبعادات موثّقة (FrmDeviceUsers/FrmFingerprintLogs عدادات أغنى خاصة، FrmFingerprintImport معالج استيراد بلا Theme — استبعاد موثّق، FrmSettings بلا شبكة)؛ 6.8: FrmDashboard وFrmMonthlySchedule وFrmLeaves خارج UI Thread | توثيق 6.5/6.8 على PR #1 |
| 7 | الوحدات تُفتح من FrmMain.OpenModule بمفاتيح مسمَّات: الرئيسية (dashboard/alerts)، الموظفون (+org)، قاعدة البيانات (settings/backup/dbinfo/dbtables/dbcleanup/demo + حوارات dbsettings/license/about) — الصلاحية تُفحص في القائمة وفي BLL (دفاع مزدوج) | FrmMain.cs:180–335 و:808+ |

**البنود المقترحة للمرحلة الثامنة (لا تنفيذ دون موافقة):**

| الوحدة | النطاق | النوع | الحالة |
|---|---|---|---|
| 8-أ | إنشاء `Docs/SCREEN_DOCS/SYSTEM.md` للشاشات العشرين — يُكتب من الكود الحرفي (نمط LEAVES.md: قسم لكل شاشة رئيسة ودمج المحرّرات المصغرة ضمن قسم أمها حيث يكرر النمط حرفيًا، المصدر فرع الكود وكومِيته، بلا BOM) | توثيقي — PR #4 | **مكتملة (2026-12-17)** — كومِيت `8695ef8` (فرع الوثائق)؛ 16 جدولًا × 16 صفًا، فحوص BOM/UTF-8/توازن الجداول خضراء |
| 8-ب | رفع صف المرحلة 8 في الجدول العام وإغلاق §1-ح بعد إنجاز 8-أ | توثيقي — PR #4 | **مكتملة (2026-12-17)** — هذا الكومِيت: صف 8 مرفوع و§1-ح مُغلقة |
| — | لا فجوة وظيفية ولا قرار صلاحيات معلّق مكتشف في المسح؛ إن ظهر شيء أثناء توثيق 8-أ يُعرض على المالك قبل أي تنفيذ | — | — |

---

## 1-ط. المرحلة التاسعة — الأمن (مُغلقة — المنهج منجز 2026-12-17: SECURITY.md `7231894` + تقسيم صف 9)

**المصدر الموثق:** أمر «تابع» (2026-12-17) بعد إغلاق المرحلة الثامنة. هذا القسم = مسح قرائي موثّق بلا تعديل كود — لا تنفيذ لأي بند أدناه دون موافقة صريحة. المصدر المرجعي = فرع الكود `vibe/moderntime2-phase1-audit-5a98c5` برأسه `7cfc11b` — كل الأرقام أدناه عبر `git show` على فرع الكود لا الشجرة العاملة (درس 7-أ).

**نطاق المرحلة (محدَّد بالدليل) — 8 شاشات (1917 سطرًا):** FrmUsers (368)، FrmPermissions (485)، FrmUserEdit (258)، FrmAuditLog (217)، FrmRoles (209)، FrmLoginHistory (173)، FrmChangePassword (113)، FrmRoleEdit (94). ملاحظة: FrmLogin (132) وُثّق سلفًا في SYSTEM.md §5 — لا يدخل النطاق.

**الواقع المُثبَّت من الكود والـBLL:**

| # | الحقيقة | الدليل |
|---|---------|--------|
| 1 | بوابات BLL كاملة: UserBLL «Users.Manage» :182/241/248/274/303/310/435/469/520 (CreateUser/Unlock/SetDisabled/ListUsers/GetUserOverrides/GetPermissionsCatalog/UpdateUser/ResetPassword/SetUserOverride) و(Users.Manage\|Roles.Manage) :296/324/345/360/388/492 (GetRoleKeys/GetRoles/CreateRole/RenameRole/DeleteRole/SetRolePermission) و«Audit.View» :317 (GetLoginHistory)؛ AuditBLL «Audit.View» :40 (Search)؛ ChangePassword :210 يتحقق من كلمة المرور الحالية للمستخدم نفسه (:216) | قراءة UserBLL (606 سطرًا) وAuditBLL (56 سطرًا) |
| 2 | تجزئة كلمات المرور: PasswordHasher v2 = PBKDF2 (Rfc2898DeriveBytes، متاح في .NET 4.0) بصيغة «PBKDF2$<iterations>$<hash-hex>»؛ v1 (SHA-256+salt) يُتحقق منه بشفافية ويُرقّى الصف إلى PBKDF2 بعد أول دخول ناجح | HR.Helpers/PasswordHasher.cs:9-20 وUserBLL:26 |
| 3 | مصفوفة الصلاحيات (FrmPermissions، 485 سطرًا): قسم 1 مصفوفة الأدوار (Admin للقراءة فقط — IsAdmin يملك كل الصلاحيات، :221/:236) وقسم 2 تجاوزات لكل مستخدم (Default/Granted/Revoked + «Remove Override»)؛ تُفتح من FrmUsers (:88) وFrmRoles (:195) | FrmPermissions.cs:11-16 و:73/:107/:134/:295 |
| 4 | إدارة المستخدمين (FrmUsers): إضافة/تعديل (FrmUserEdit)/إيقاف-تفعيل/فتح حساب/إعادة تعيين كلمة مرور/صلاحيات؛ عداد/فراغ بنمط ListScreens (:96/:108)؛ زر الكتابة خلف HasAnyPermission({Users.Manage, Roles.Manage}) (:114) | FrmUsers.cs |
| 5 | إدارة الأدوار (FrmRoles + FrmRoleEdit 94 سطرًا): دور جديد/إعادة تسمية/حذف/منح الصلاحيات؛ عداد/فراغ (:77/:89)؛ حذف الدور آمن داخل BLL (CountUsersInRole :409) | FrmRoles.cs وFrmRoleEdit.cs |
| 6 | سجلات القراءة: FrmLoginHistory (آخر 1000 محاولة، فلتر مستخدم، عداد/فراغ :70/:81، «Audit.View») وFrmAuditLog (آخر 1000 عملية، فلاتر إجراء/جدول/تاريخ بـEnter :106/:116، عداد/فراغ :133/:144) | الملفان |
| 7 | FrmChangePassword (قاعدة S-01): وضع إلزامي `_mandatory` لا يُغلق حتى ينجح التغيير (FormClosing :60-62)؛ يُفتح كحاجز من FrmLogin (:105) ومن FrmMain | FrmChangePassword.cs:11-15 |
| 8 | صفر TODO/FIXME/HACK في الثماني شاشات؛ مفاتيح OpenModule: users/audit/logins/roles (FrmMain.cs:830/831/834/857)؛ FrmPermissions/FrmUserEdit/FrmRoleEdit حوارات داخلية لا مفاتيح قائمة | مسح grep + FrmMain |

**البنود المقترحة للمرحلة التاسعة (لا تنفيذ دون موافقة):**

| الوحدة | النطاق | النوع | الحالة |
|---|---|---|---|
| 9-أ | إنشاء `Docs/SCREEN_DOCS/SECURITY.md` للشاشات الثماني — يُكتب من الكود الحرفي (نمط LEAVES.md: 6 أقسام عبر عائلتَي دمج FrmUsers+FrmUserEdit وFrmRoles+FrmRoleEdit، المصدر فرع الكود وكومِيتَه، بلا BOM) | توثيقي — PR #4 | **مكتملة (2026-12-17 — كومِيت `7231894`)** |
| 9-ب | تقسيم صف «9–12» في الجدول العام إلى صف مستقل للمرحلة 9 ورفعه إلى مكتملة وإغلاق §1-ط بعد إنجاز 9-أ | توثيقي — PR #4 | **مكتملة (2026-12-17)** — هذا الكومِيت: الصف مقسوم و§1-ط مُغلقة |
| — | لا فجوة وظيفية ولا قرار صلاحيات معلَّق مكتشف في المسح: كل البوابات ظاهرة في UI (FrmUsers:114) وخلفيًا في BLL (UserBLL/AuditBLL)؛ إن ظهر شيء أثناء توثيق 9-أ يُعرض على المالك قبل أي تنفيذ | — | — |

---

## 1-ي. المرحلة العاشرة — التقارير (مُغلقة — المنهج منجز 2026-12-17: REPORTS.md `f4a7777` + رفع صف 10)

**المصدر الموثق:** أمر «تابع» (2026-12-17) بعد إغلاق المرحلة التاسعة. هذا القسم = مسح قرائي موثّق بلا تعديل كود — لا تنفيذ لأي بند أدناه دون موافقة صريحة. المصدر المرجعي = فرع الكود `vibe/moderntime2-phase1-audit-5a98c5` برأسه `7cfc11b` — كل الأرقام أدناه عبر `git show` على فرع الكود لا الشجرة العاملة (درس 7-أ).

**نطاق المرحلة (محدَّد بالدليل) — شاشتان (1368 سطرًا):** FrmReports (884) وFrmPrintSettings (484). ملاحظة النطاق: FrmPreviewHost (197) محصور `#if DEBUG` وأُخرّج من إبراج الإنتاج ووُثّق سلفًا في SYSTEM.md §17 — لا يدخل النطاق (مثل FrmLogin في §1-ط).

**الواقع المُثبَّت من الكود:**

| # | الحقيقة | الدليل |
|---|---------|--------|
| 1 | فتح FrmReports عبر NavItem «reports» — «مركز التقارير (المعاينة والطباعة والتصدير)» بمفتاح «Reports.View» واختصار Ctrl+D7؛ OpenModule case "reports" :829 | FrmMain.cs:279-281/:829 |
| 2 | 25 تقريرًا في ReportCodes (:19-31) بأسماء عربية في ReportNames (:57-89)، مصنّفة في 7 فئات (Attendance/Fingerprints/Leaves/Schedules/Workforce/Requests/System — IA-3 المرحلة الثالثة) بمحاذاة فهرسية مع المصفوفات الأخرى؛ docstring الأول يقول «nine reports» — قديم والحقيقة 25 (docstring قديم ثانٍ مثل SHA-256 في 9) | FrmReports.cs:12-16/:19-31/:57-89/:124-145 |
| 3 | ثلاثة تقارير إدارية فقط (المستخدمون والأدوار، سجل محاولات الدخول، سجل العمليات — ReportAdminOnly :48-55) خلف AdminReportKeys {Users.Manage, Settings.Manage} :42-45: إخفاء من القائمة (:209) + RequireAnyPermission في Reload :717/722/727 (دفاع في العمق — rule 11) | FrmReports.cs:42-55/:209/:717-727 |
| 4 | فلاتر مشتركة: فئة ، تقرير، قسم، موظف (_txtEmployee)، فلتر سياقي حسب FilterModes (Status/Type/Device/Archived)، من/إلى مع ShowCheckBox (افتراضي: أول الشهر الحالي → اليوم) | FrmReports.cs:96-145/:146-293/:279/:292 |
| 5 | التصدير: Excel عبر ExcelWriter.Export (SpreadsheetML 2003، UTF-8+RTL — docstring :21)، CSV عبر CsvWriter (UTF-8 BOM — منقول من FrmMonthlySchedule بالمرحلة الثالثة) | FrmReports.cs:809-860+ |
| 6 | الطباعة عبر GridPrintHelper.Print(_grid, title, _report.PeriodText)؛ عدّاد/فراغ بنمط ListScreens مع رسالة «لا توجد بيانات لهذا التقرير ضمن الفلاتر المحددة.»؛ زر CSV معطّل حتى أول عرض (:320/:790) | FrmReports.cs:306-353/:798-806/:758-788 |
| 7 | FrmPrintSettings: كل القيم مفاتيح AppSettings عبر PrintOptions.Key* (KeyLogoRight/KeyLogoLeft/KeyLogoHeight/KeyHeaderText/KeyFooterText/KeyShowDate/KeyShowPage/KeyShowSignature/KeySignatureText — rule 36، لا شيء hardcoded)؛ شعاران يمين/يسار واحد أو أكثر لكل جهة بترتيب (تقديم/تأخير) وارتفاع 24–120 افتراضي 48؛ الحفظ عبر SettingsBLL.Create (مفاتيح جديدة)/Save (موجودة) بتحقق وتدقيق + إبطال كاش الصور بعده؛ معاينة ليفة قبل الحفظ من القيم الحالية (:462) | FrmPrintSettings.cs:11-21/:267-276/:394-405/:462 |
| 8 | صفر TODO/FIXME/HACK في الثلاثة؛ مفتاح NavItem «printsettings» «إعدادات الطباعة والشعارات» بمفتاحين {Settings.Manage, Print.Manage}؛ OpenModule case "printsettings" :838؛ المحرك ReportEngine في HR.Services (مستدعى من :624+ بدون SQL في UI) | مسح grep + FrmMain.cs:296-297/:838 + FrmReports.cs:624+ |

**البنود المقترحة للمرحلة العاشرة (لا تنفيذ دون موافقة):**

| الوحدة | النطاق | النوع | الحالة |
|---|---|---|---|
| 10-أ | إنشاء `Docs/SCREEN_DOCS/REPORTS.md` للشاشتين — يُكتب من الكود الحرفي (نمط LEAVES.md: جدول 16 عنصرًا لكل شاشة — قسم FrmReports وقسم FrmPrintSettings، المصدر فرع الكود وكومِيتَه، بلا BOM) | توثيقي — PR #4 | **مكتملة (2026-12-17)** — كومِيت `f4a7777` (فرع الوثائق): قسمان × 16 صفًا، فحوص BOM/UTF-8/توازن الجداول خضراء |
| 10-ب | رفع صف 10 في الجدول العام (من الصف المقسوم «10–12») إلى مكتملة وإغلاق §1-ي بعد إنجاز 10-أ | توثيقي — PR #4 | **مكتملة (2026-12-17)** — هذا الكومِيت: الصف مقسوم و§1-ي مُغلقة |
| — | لا فجوة وظيفية ولا قرار صلاحيات معلّق مكتشف في المسح: الفتح بمفاتيح NavItems والحماية الإدارية مزدوجة (إخفاء + RequireAnyPermission)؛ إن ظهر شيء أثناء توثيق 10-أ يُعرض على المالك قبل أي تنفيذ | — | — |

## 1-ك. المرحلة الحادية عشرة — النسخ الاحتياطي والتثبيت (المسح الموثّق — بانتظار الموافقة)

**المصدر الموثق:** أمر «تابع» (2026-12-17) بعد إغلاق المرحلة العاشرة. هذا القسم = مسح قرائي موثّق بلا تعديل كود — لا تنفيذ لأي بند أدناه دون موافقة صريحة. المصدر المرجعي = فرع الكود `vibe/moderntime2-phase1-audit-5a98c5` برأسه `7cfc11b` — كل الأرقام أدناه عبر `git show` على فرع الكود لا الشجرة العاملة (درس 7-أ).

**نطاق المرحلة (محدَّد بالدليل) — المحركات والمثبِّت (1443 سطرًا):** محرك النسخ: BackupBLL (504) + PostgreSqlBackupRunner (376) + BackupDAL (70) + BackupLog (31) = 981؛ محرك الإعداد: DatabaseSetupBLL (352)؛ المثبِّت: `Installer/ModernTimeSetup.iss` (110). **ملاحظة النطاق:** شاشات UI الخاصة بهذه الوحدة وُثِّقت سلفًا ضمن SYSTEM.md (المرحلة 8): §9 FrmBackupRestore، §15 عائلة FrmDatabaseSetup+FrmDatabaseSettings، §3 FrmSplash، و§14 FrmDataTransfer (نقل البيانات موضوع مستقل) — خارج النطاق وفق قاعدة FrmLogin في §1-ط؛ توثيق هذه المرحلة يغطي طبقة المحرك والمثبِّت خلف تلك الشاشات.

**الواقع المُثبَت من الكود:**

| # | الحقيقة | الدليل |
|---|---------|--------|
| 1 | BackupBLL (rule 23): أربعة أنواع نسخ Manual/Auto/PreRestore/PreCleanup؛ الوجهة = مفتاح «Backup.Folder» وإلا DataFolder\Backups (تُنشأ عند الطلب)؛ بوابة RequirePermission(«Backup.Execute») لكل النسخ عدا Auto؛ BackupForMaintenance لأدوات الصيانة المميزة (مناديها يفرض صلاحيته الخاصة)؛ توجيه المحرك عبر Db.IsPostgreSqlActive | BackupBLL.cs:16-27/:34-46/:50-67/:70-77 |
| 2 | التحقق B-01: نسخة Access تُفتح كقاعدة Jet قبل الوثوق — توقيع «Standard Jet DB» عند الإزاحة 4، حجم ≥4096 بايت، فتح كتالوج المخطط؛ النسخة التالفة تُسجَّل Failed وتُدقَّق ولا تُحتسب في LastBackupTime فيُعاد التلقائي؛ PostgreSQL: أرشيف pg_dump بصيغة مخصصة (.dump) يُتحقق بـ«pg_restore --list» قبل الوثوق | BackupBLL.cs:83-100/:219-263/:103-135 |
| 3 | الاستعادة: بوابة RequireAnyPermission {Backup.Restore\|Backup.Execute} في BLL؛ رفض صريح عربي للنسخ غير الصالحة (البيانات الحالية لا تُمس)؛ نسخة أمان PreRestore تُؤخذ أولًا ثم الاستبدال؛ سجل BackupLog بنوع Restore + تدقيق Backup.Restore؛ عقد الصيانة الأحادية: إغلاق بقية الأجهزة إلزامي رسالةً | BackupBLL.cs:269-297/:302-336 |
| 4 | النسخ التلقائي: مؤقّت FrmMain كل 60 ثانية → RunAutoBackupIfDue: Backup.AutoEnabled (افتراضي true) + Backup.AutoTime (افتراضي 23:30) + مرة واحدة يوميًا عبر LastBackupTime(TypeAuto)؛ الإخفاق يُسجَّل ولا يُعطِّل العمل؛ شريط الحالة يعرض «آخر نسخة» بلون حسب الحالة | FrmMain.cs:64-66/:594-613 + BackupBLL.cs:379-409 |
| 5 | الاحتفاظ: PurgeExpiredBackups يفرض Backup.RetentionDays (افتراضي 30، ≤0 يبقي الكل) بحذف ModernTime_*.mdb/*.dump الأقدم — إصلاح جذري لإعداد كان موجودًا بلا تنفيذ؛ إخفاقات الحذف تُسجَّل ولا تُفسد نتيجة النسخ | BackupBLL.cs:180-218 |
| 6 | الضغط (Access حصرًا): JRO late-bound COM بلا مرجع تجميع جديد؛ نسخة مؤقتة + نسخة أمان .before-compact.bak + تبديل مع تراجع عند الفشل؛ على PostgreSQL توجيه صريح لـVACUUM؛ DatabaseSizeBytes موجَّه بالمحرك (pg_database_size في BackupDAL — لا SQL خاص بالمحرك في BLL) | BackupBLL.cs:437-504/:412-434 + BackupDAL.cs:41-47 |
| 7 | PostgreSqlBackupRunner: أداة pg_dump/pg_restore تُحدَّد وقت التشغيل: «Backup.PgToolsFolder» (rule 36) ثم PATH ثم مجلدات تثبيت PostgreSQL المعيارية؛ كلمة مرور قاعدة البيانات تنتقل فقط عبر متغير البيئة PGPASSWORD لعملية الابن — لا في وسائط العملية (ظاهرة في مدير المهام) ولا في السجلات؛ LocateTool يعمل حتى بلا مخزن إعدادات (أول تشغيل/CI) | PostgreSqlBackupRunner.cs:12-21/:24-75 |
| 8 | الإعداد/التشغيل الأول: بوابة Program.Main — HasSavedConfiguration وإلا FrmDatabaseSetup (الإلغاء يخرج من التطبيق) ثم ActivateSavedEngine + BootstrapSavedPostgreSql (يعيد استخدام مشفّر DPAPI المحفوظ) أو BootstrapBLL.EnsureDatabase (Access)؛ DatabaseSetupBLL: كلمة المرور مشفّر DPAPI فقط ولا يُكشف للواجهة (LoadSavedConfiguration يفرغها)؛ SaveConfiguration (بوابة أولى بلا جلسة) مقابل SaveConfigurationForSettings/TestConnectionForSettings خلف {Database.Manage\|Settings.Manage} + تدقيق؛ VerifyInstallation (بند 5.2) قراءة فقط؛ المثبِّت ModernTimeSetup.iss v2.0.0: لا يثبّت PostgreSQL أبدًا، تحقق .NET 4.8 (Registry Release ≥ 528040) بفتح صفحة التنزيل، بيانات المستخدم في {commonappdata}\MGO.HR (Database/Configuration/Logs/Backups/Temporary) بلا ترحيل صامت للتثبيتات القائمة والبيانات تبقى عند إزالة التثبيت | Program.cs:33-53 + DatabaseSetupBLL.cs:12-49/:108-145/:171-181 + ModernTimeSetup.iss:1-16/:33-60/:73-110 |

**البنود المقترحة للمرحلة الحادية عشرة (لا تنفيذ دون موافقة):**

| الوحدة | النطاق | النوع | الحالة |
|---|---|---|---|
| 11-أ | إنشاء `Docs/BACKUP_INSTALL.md` (بلا BOM) — ثلاثة أقسام: (1) محرك النسخ الاحتياطي/الاستعادة (BackupBLL + PostgreSqlBackupRunner + BackupDAL + BackupLog — بمرجع متبادل لشاشة SYSTEM.md §9)؛ (2) محرك الإعداد والتشغيل الأول (DatabaseSetupBLL + بوابة Program.Main — مرجع متبادل لـ§15)؛ (3) المثبِّت ModernTimeSetup.iss بقرارات نشره — المصدر فرع الكود وكومِيتُه | توثيقي — PR #4 | بانتظار الموافقة |
| 11-ب | رفع صف 11 في الجدول العام (من الصف المُقسَّم «11–12») إلى مكتملة وإغلاق §1-ك بعد إنجاز 11-أ | توثيقي — PR #4 | بانتظار الموافقة |
| — | لا فجوة وظيفية ولا قرار صلاحيات معلّق مكتشف في المسح: بوابات النسخ/الاستعادة/الإعداد كلها خلف صلاحيات BLL مع تدقيق؛ إن ظهر شيء أثناء توثيق 11-أ يُعرض على المالك قبل أي تنفيذ | — | — |

---

## 2. آلية التنفيذ الثابتة (من البرومبت §17)

تحليل ← خطة ← تنفيذ (أصغر تغيير صحيح) ← اختبار (CI: بناء + 154 اختبار = البوابة الحقيقية) ← توثيق ← تقرير إنجاز ← **توقف**.

## 3. التعارضات المحسومة سلفًا (لا تُعاد مناقشتها دون أمر المالك)

- M1: أداة تغطية الشاشة تبقى مرتبطة بالشهر المحمّل داخل `FrmMonthlySchedule`؛ تقرير المركز إضافة لا نقل (منفّذ `a398404`).
- CSV في الجدول انتقل للمركز (P3b) — توثيق سابق لا يُلغى.
- الأجهزة خارج مساحة الاعتماد: مراقبة لا اعتماد (منفّذ `de07c6a`).
