# توثيق الشاشات — الوحدة: التقارير والطباعة (المرحلة العاشرة — بند 10-أ)

> النموذج المعتمد §7 من مخطط المنتج المؤسسي: وثيقة مكتوبة من قراءة فعلية للكود المصدري
> لشاشتي التقارير (FrmReports وFrmPrintSettings) وليست من أسماء النوافذ. المصدر: فرع الكود
> `vibe/moderntime2-phase1-audit-5a98c5` (آخر كومِيت `7cfc11b`) — 2 ملفان بمجموع 1368 سطرًا
> (FrmReports 884، FrmPrintSettings 484)؛ كل الأرقام والأدلة أدناه من الكود الحرفي.
> FrmPreviewHost (197 سطرًا) خارج هذه الوحدة عمدًا: محصور `#if DEBUG` حصريًا ومُخرَّج من
> إبراج الإنتاج ووُثِّق سلفًا ضمن SYSTEM.md §17 (قاعدة FrmLogin في §1-ط).
> لا عائلات دمج في هذه الوحدة — الشاشتان مستقلتان بنيتين ووظيفتين.
> لا قرار صلاحيات معلَّق في هذه الوحدة: مفاتيح الفتح ظاهرة في NavItems (FrmMain) والحماية
> الإدارية مزدوجة في FrmReports (إخفاء + RequireAnyPermission) والحفظ خلف SettingsBLL.
> ملاحظة docstring: docstring FrmReports يقول «nine reports» — قديم؛ الحقيقة المثبتة 25
> تقريرًا في ReportCodes (:19-31) — docstring قديم ثانٍ مثل SHA-256 في FrmUsers.

---

## 1. FrmReports — مركز التقارير (المعاينة والطباعة والتصدير)

| # | العنصر | الوصف كما هو مبني |
|---|---|---|
| 1 | اسم الشاشة | FrmReports («التقارير») — ترويسة «التقارير — معاينة على الشاشة وتصدير إلى Excel (UTF-8 / RTL)» (FrmReports.cs:167) |
| 2 | الوحدة الرئيسية | التقارير (المرحلة العاشرة) — NavItem «reports» «مركز التقارير (المعاينة والطباعة والتصدير)» بمفتاح «Reports.View» واختصار Ctrl+D7 (FrmMain.cs:279-281)؛ OpenModule case "reports" :829 |
| 3 | الغرض | متصفح تقارير قراءة فقط: اختيار أحد 25 تقريرًا، تطبيق الفلاتر المشتركة، معاينة النتائج في شبكة، طباعة أو تصدير إلى Excel/CSV (docstring :12-21) |
| 4 | المستخدمون المستهدفون | جميع مستخدمي النظام (القراءة بلا صلاحية خاصة على مستوى تقرير — قرار D5)؛ التقارير الإدارية الثلاثة لمسؤولي النظام (Users.Manage أو Settings.Manage) |
| 5 | الصلاحيات المطلوبة | فتح الشاشة بمفتاح NavItem «Reports.View»؛ التقارير الإدارية الثلاثة (UsersReport/LoginHistoryReport/AuditTrail — ReportAdminOnly :48-55) خلف AdminReportKeys {Users.Manage, Settings.Manage} :42-45: إخفاء من قائمة التقارير (:209 RepopulateReports) + RequireAnyPermission في Reload (:717/722/727 — دفاع في العمق، rule 11)؛ D5: لا صلاحية على مستوى تقرير |
| 6 | مصادر البيانات | HR.Services.ReportEngine حصرًا لكل التقارير (استدعاءات :624-716)؛ OrganizationBLL.Rows(LookupTable.Departments, true) لقائمة الأقسام (:403)؛ DeviceBLL.GetAll(true) لفلتر الجهاز (:476/:535)؛ EmployeeResolve.ToId لفلتر الموظف (:608) — صفر SQL في UI (قراءة فقط لا كتابة) |
| 7 | الإجراءات المتاحة | «عرض» (_btnRefresh → Reload)؛ «طباعة» (OnPrintClick → GridPrintHelper.Print(_grid, title, _report.PeriodText) :798-806)؛ «تصدير إلى Excel» (OnExportClick → ExcelWriter.Export — SpreadsheetML 2003 UTF-8+RTL)؛ «تصدير CSV» (OnExportCsvClick → CsvWriter UTF-8 BOM — منقول من FrmMonthlySchedule بالمرحلة 3)؛ زرا التصدير معطّلان حتى أول عرض (:320/:326، تفعيل في RenderReport :790) |
| 8 | الفلاتر | الوحدة (7 فئات — CategoryCodes :124-127)، التقرير، القسم، الموظف (_txtEmployee)، فلتر سياقي حسب FilterModes (:96-110): Status (كل الحالات/معلّق/معتمد/مرفوض)، Type (كل الأنواع/إنذار/خصم/جزاء/غياب/مخالفة)، Device (كل الأجهزة + أسماء الأجهزة)، Archived (النشطون فقط/يشمل المؤرشفين)؛ من/إلى مع ShowCheckBox (افتراضي: أول الشهر الحالي → اليوم :279/:292)؛ مبادلة تلقائية إذا كان «إلى» قبل «من» (Reload)؛ تلميحات سياقية لكل تقرير (UpdateHint :571-620) |
| 9 | الأعمدة | ديناميكية من ReportData.Columns (Name/Header/Width — AddColumn :867-876، FillWeight، SortMode NotSortable)؛ صف الإجماليات يُلحق بخط عريض عند وجوده (TotalsRow :777-788) |
| 10 | الحالات | عدّاد نتائج ListScreens.CreateCountLabel (:351) + رسالة فراغ «لا توجد بيانات لهذا التقرير ضمن الفلاتر المحددة.» ListScreens.CreateEmptyLabel (:353) بتحديث UpdateCount/UpdateEmpty في RenderReport (:754/:789-790)؛ زرا التصدير معطل/مفعل حسب وجود تقرير معروض |
| 11 | رسائل التحقق | «تقرير الحضور اليومي يتطلب تحديد فترة (من / إلى).» (ShowInfo عند إلغاء التحديد)؛ «تقرير سجل تغييرات الموظف يتطلب تحديد الموظف في فلتر الموظف.»؛ «اعرض التقرير أولاً ثم اطبع.»/«اعرض التقرير أولاً قبل التصدير.»؛ نمط Reload: BusinessException→Theme.ShowError، غيره→Logger.LogError("FrmReports.Reload")+«حدث خطأ أثناء بناء التقرير.» |
| 12 | الشاشات المرتبطة | FrmMain (NavItem/Ctrl+D7/فتح MDI)؛ FrmPrintSettings (إعدادات ترويسة وتذييل وشعارات الطباعة المشتركة)؛ SYSTEM.md §17 FrmPreviewHost (معاينة DEBUG فقط)؛ شاشات المصدر التي تصدر عنها بيانات التقارير (الصلاحيات، الإجازات، الحضور…) |
| 13 | التقارير المرتبطة | هذه الشاشة هي مركز التقارير نفسه — 25 تقريرًا في 7 فئات (Attendance/Fingerprints/Leaves/Schedules/Workforce/Requests/System — IA-3، محاذاة فهارس مع الأكواد والأسماء والفلاتر) |
| 14 | قواعد العمل | قراءة فقط عبر ReportEngine (لا كتابة، D5)؛ التقارير الإدارية مزدوجة الحماية (إخفاء + بوابة في Reload)؛ الشهر يُؤخذ من تاريخ البداية للتقارير الشهرية (MonthlySummary/DepartmentSummary/LateSummary/AttendanceMatrix/SchedulesReport/ScheduleCoverage/OvertimeSummary)؛ سنة الرصيد والسنة المالية من تاريخ البداية (LeaveBalances — LeaveSummaryByType عبر LeaveBLL.FiscalStart/End)؛ RawFingerprint: عند إلغاء تحديد الفترة افتراضي آخر 30 يومًا و«إلى» تمتد لنهاية اليوم (AddDays(1).AddSeconds(-1))؛ حجم سجل محاولات الدخول ثابت 500 |
| 15 | حالة التنفيذ الحالية | كاملة — 6.2 (Theme.Apply/StyleHeader/StyleGrid) و6.5 (عداد/فراغ عبر ListScreens) مطبقة؛ لا TODO/FIXME/HACK في الملف |
| 16 | التغييرات المقترحة | لا فجوة وظيفية موثقة (§1-ي)؛ docstring «nine reports» قديم (الحقيقة 25) ويُوصى بتحديثه نصيًا لاحقًا دون تغيير سلوك |

---

## 2. FrmPrintSettings — إعدادات الطباعة والشعارات

| # | العنصر | الوصف كما هو مبني |
|---|---|---|
| 1 | اسم الشاشة | FrmPrintSettings («إعدادات الطباعة») — ترويسة «إعدادات الطباعة — تنطبق على جميع التقارير والقوائم المطبوعة» (FrmPrintSettings.cs:47) |
| 2 | الوحدة الرئيسية | التقارير (المرحلة العاشرة) — NavItem «printsettings» «إعدادات الطباعة والشعارات» بمفتاحين {Settings.Manage, Print.Manage} (FrmMain.cs:296-297)؛ OpenModule case "printsettings" :838 |
| 3 | الغرض | إعدادات الطباعة المشتركة لكل التقارير والقوائم المطبوعة: شعارات يمين/يسار (واحد أو أكثر لكل جهة مع ترتيب)، ارتفاع الشعار، نص أعلى التقرير (اسم الشركة)، تذييل مخصص، مفاتيح تاريخ الطباعة/رقم الصفحة/منطقة التوقيع وعنوانها (docstring :11-21) |
| 4 | المستخدمون المستهدفون | مسؤولو النظام وأصحاب «Settings.Manage» أو «Print.Manage» |
| 5 | الصلاحيات المطلوبة | الفتح بمفتاحي NavItem {Settings.Manage, Print.Manage} (FrmMain.cs:296-297)؛ الحفظ عبر SettingsBLL.Create/Save بخلفية الإعدادات — rule 36: كل القيم مفاتيح AppSettings ولا شيء hardcoded |
| 6 | مصادر البيانات | SettingsBLL.GetString/GetInt/GetBool (LoadFromSettings :267-276)؛ PrintOptions.Key* — KeyLogoRight/KeyLogoLeft/KeyLogoHeight/KeyHeaderText/KeyFooterText/KeyShowDate/KeyShowPage/KeyShowSignature/KeySignatureText؛ PrintOptions.LoadImages + InvalidateCache؛ File.ReadAllBytes للمعاينة المصغرة (ReloadSide :310-329)؛ GridPrintHelper.Print للمعاينة الحية (:462-466) |
| 7 | الإجراءات المتاحة | «حفظ الإعدادات» (OnSaveClick :394)؛ «معاينة ليفة (قبل الحفظ)» (OnPreviewClick :462 — مستند نموذجي 3 أعمدة يُطبع من القيم الحالية دون حفظ)؛ لكل جهة شعارات أربعة أزرار: «إضافة شعار…» (OpenFileDialog متعدد الاختيار — OnAddLogoClick :331)؛ «إزالة المحدد» (:351)؛ «تقديم»/«تأخير» (OnMoveClick — إعادة ترتيب مع أو بدون تحديد المربع :364) |
| 8 | الحقول | _lstRight/_lstLeft (CheckedListBox — CheckOnClick، قائمة مسارات مفصولة بفاصلة منقوطة)؛ _picRight/_picLeft (معاينة Zoom لأول مسار في كل جهة)؛ _numHeight (ارتفاع الشعار 24–120 افتراضي 48)؛ _txtHeader (MaxLength 100)؛ _txtFooter (MaxLength 100 — الافتراضي Modern Time)؛ _txtSignature (MaxLength 60 — الافتراضي «التوقيع والاعتماد»)؛ _chkDate/_chkPage/_chkSignature |
| 9 | التغذية الحية | لا شبكة — معاينة مصغرة حية لكل جهة عبر ReloadSide (تُعاد بعد كل إضافة/إزالة/ترتيب)؛ معاينة ليفة كاملة عبر BuildProfile → GridPrintHelper.Print (:468-484) من snapshot القيم الحالية |
| 10 | الحالات | شاشة إعدادات بلا عداد/رسالة فراغ؛ ReloadSide يعبّئ القائمة مع تحديد كل البنود (checked=true)؛ رسائل النتيجة عبر Theme.ShowInfo/ShowError |
| 11 | رسائل التحقق | «تم حفظ إعدادات الطباعة. ستطبق على جميع التقارير من المعاينة التالية.»؛ نمط OnSaveClick: BusinessException→Theme.ShowError، غيره→Logger.LogError("FrmPrintSettings.OnSaveClick")+«حدث خطأ أثناء حفظ إعدادات الطباعة.»؛ SaveKey (:384-392): يتخطى القيم المتطابقة حرفيًا (Ordinal)، ينشئ المفتاح عند غيابه فقط بقيمة غير فارغة، ويحفظ في الموجود |
| 12 | الشاشات المرتبطة | FrmReports (الطباعة عبر GridPrintHelper)؛ كل الشاشات ذات الطباعة عبر GridPrintHelper/PrintOptions (الجداول الشهرية، القوائم)؛ FrmSettings (نفس عائلة مفاتيح AppSettings)؛ FrmMain (NavItem) |
| 13 | التقارير المرتبطة | لا تقارير خاصة بها — مخرجاتها (الشعارات والترويسة والتذييل والتوقيع) تنطبق على ترويسة/تذييل كل التقارير والقوائم المطبوعة |
| 14 | قواعد العمل | كل القيم مفاتيح AppSettings عبر PrintOptions (لا شيء hardcoded — rule 36)؛ الحفظ Create (مفاتيح جديدة)/Save (موجودة) مع توثيق كل مفتاح، ثم PrintOptions.InvalidateCache() ليقرأ الطباعة التالية الإعداد الجديد؛ المعاينة الليفة من القيم الحالية قبل الحفظ عمدًا؛ ارتفاع الشعار مقيد 24–120 عند التحميل والحفظ |
| 15 | حالة التنفيذ الحالية | كاملة — 6.2 (Theme.Apply/StyleHeader) مطبقة؛ لا TODO/FIXME/HACK في الملف |
| 16 | التغييرات المقترحة | لا فجوة وظيفية موثقة (§1-ي) |

---

## ملحق الوثيقة — حدود التغطية

- التغطية: 2 ملفين شاشة بمجموع 1368 سطرًا عبر قسمين مستقلين (FrmReports 884، FrmPrintSettings 484) — لا عائلات دمج في هذه الوحدة.
- FrmPreviewHost (197 سطرًا) خارج هذه الوحدة عمدًا: محصور `#if DEBUG` حصريًا ومُخرَّج من إبراج الإنتاج ووُثِّق سلفًا ضمن SYSTEM.md §17 (نمط استثناء FrmLogin في §1-ط).
- بوابات الصلاحيات الموثقة من الكود: NavItem «reports» بمفتاح «Reports.View» (FrmMain.cs:279-281)؛ AdminReportKeys {Users.Manage, Settings.Manage} مع إخفاء (:209) وRequireAnyPermission في Reload (:717/722/727)؛ NavItem «printsettings» بمفتاحين {Settings.Manage, Print.Manage} (FrmMain.cs:296-297).
- docstring FrmReports «nine reports» قديم — الحقيقة المثبتة 25 تقريرًا (ReportCodes :19-31)؛ كُتبت الحقيقة الرائجة في هذه الوثيقة كما في معالجة docstring FrmUsers (SECURITY.md).
- لم يُختبر: المظهر البصري وRTL (اختبارات G5 عند المالك)؛ هذه الوثيقة توثيقية من الكود الحرفي ولا تغيّر أي سلوك.
