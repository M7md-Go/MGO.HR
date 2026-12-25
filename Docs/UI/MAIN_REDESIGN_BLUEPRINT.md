# PHASE 07 — Main Application Redesign Blueprint

> **الغرض:** مخطط إعادة التصميم للشاشات الأربع الرئيسية (FrmMain، FrmLogin، FrmSplash، FrmModuleHome) **للاعتماد قبل التنفيذ**.
> **المنهج:** قراءة كل شاشة كاملة سطرًا سطرًا (المجموع 1622 سطرًا) من فرع الكود عند كومِيت `0ba6a21` — كل رقم أدناه من الكود الفعلي، لا افتراض.
> **الالتزام:** لا تعديل بصري إنتاجي قبل موافقة المالك الصريحة على البنود 7-أ … 7-د.
> **الأولوية الحاكمة:** Architecture Integrity → Functionality → Responsiveness → Visual Quality → Maintainability.
> **القيود:** C# 5 حرفي، لا حذف وظائف، لا تغيير قواعد عمل/صلاحيات/منطق إجازات/ورديات/تقارير، لا تعديل بنية قواعد البيانات، Dark Theme مؤجَّل (Light فقط).

---

## 0. حصيلة المسح الموثّقة

| الشاشة | الملف | الأسطر | BOM | أسلوب التخطيط الحالي |
|---|---|---|---|---|
| FrmMain | `HR.UI/UI/FrmMain.cs` | 1088 | **نعم** (EF BB BF) | إنشاء برمجي كامل؛ قوائم + أشرطة Dock + TabControl OwnerDraw + MDI |
| FrmLogin | `HR.UI/UI/FrmLogin.cs` | 133 | لا | **إحداثيات مطلقة** (Location/Size) داخل حوار ثابت 400×230 |
| FrmSplash | `HR.UI/UI/FrmSplash.cs` | 215 | لا | **Dock كامل** (بلا إحداثيات مطلقة عدا الرسم الداخلي) + مؤقت رسم 50ms |
| FrmModuleHome | `HR.UI/UI/FrmModuleHome.cs` | 186 | لا | **FlowLayoutPanel كامل** (TopDown + AutoScroll) + LinkLabel |

**قاعدة MDI المثبتة (مكررة من DESIGN_SYSTEM):** `Theme.Apply(this, false)` على FrmMain وFrmModuleHome لأن `WS_EX_LAYOUTRTL` غير مدعوم لأبناء/آباء MDI؛ الاتجاه يأتي من حاويات RTL صريحة. أي عنصر جديد داخل FrmMain يلتزم بنفس النمط.

---

## 1. البند 7-أ — FrmMain (الإطار الرئيسي، 1088 سطرًا)

### 1.1 الحالة الحالية (بالأسطر)

- **المُنشئ (:43-103):** `Theme.Apply(this, false)` + `IsMdiContainer = true` + `Size = new Size(1200, 720)` ثم `Theme.ApplyMinimumSize(this)` ثم `WindowState = Maximized`؛ `FormClosing += OnFormClosingUserCheck`؛ `MdiChildActivate → SyncTabs()` (:58)؛ ترتيب البناء :60-63 (`BuildStatusBar → BuildInfoBar → BuildTabs → BuildMenu`)؛ مؤقت 60 ثانية (نسخ تلقائي، تنزيل تلقائي، عدّاد تنبيهات، شريط معلومات، ساعة، بوابة ترخيص تجريبي).
- **OnShown (:86-91):** بوابة `CheckLicenseOnStartup()` (:101-128) — حظر إنشاء عند ترخيص غير صالح — ثم `OpenModule("dashboard")`.
- **BuildMenu (:168-380):** MenuStrip بخلفية ToolbarColor؛ **8 مجموعات** اختصارات Ctrl+D1…D8؛ submenus متداخلة (StoreGroup)؛ اختصارات F5/F6/F7؛ `DialogItem` للمعالجات المباشرة؛ غير المصرح: `Enabled=false` + `Available=false`؛ شريط علوي معاكس RTL (فاصل + تنبيهات + كتلة العلامة)؛ `HideUnauthorizedAndEmpty` يخفي المجموعات الفارغة ويمسح اختصاراتها.
- **CollectNavLinks:** المصدر الواحد لصفحات هبوط الوحدات (FrmModuleHome يمشي الشجرة عبر Tag=NavItem).
- **BuildInfoBar (:501-515):** شريط علوي 26px — «الشركة | الفرع | السنة المالية | المستخدم (الدور)» عبر BLL حصرًا؛ RefreshInfoBar (:523-592) وRefreshBackupStatus (:595) وRefreshClock (:625) وUpdateConnectionStatus (:637) كلها Never-throw مع `Logger.LogError`.
- **ProcessCmdKey (:649):** Ctrl+W يغلق MDI child النشط.
- **شريط التبويبات (:661-795):** TabControl Dock=Top ارتفاع 30، OwnerDrawFixed (عنصر 190×28)، رسم يدوي (محدد = HeaderColor/أبيض؛ غير محدد = ToolbarColor/NavIdleText)، مربع إغلاق X مرسوم 13×13، SyncTabs (:688) بـ`_syncingTabs` guard، TabsMouseClick (:776) يغلق/يفعّل عبر Tag=Form.
- **OpenModule(string id) (:796-866):** إعادة استخدام child موجود بنفس Tag؛ switch بحوالي 55 معرفًا؛ **ShowForm (:869-888):** نسخة واحدة لكل (نوع + Tag)، `WindowState = Maximized`، `FormClosed → SyncTabs + RefreshAlertsCounter`.
- **معالجات الحوارات:** OnDatabaseSettingsClick (:890) وOnDataTransferClick (:903) خلف بوابة {Database.Manage | Settings.Manage}؛ OnAboutClick (:918)؛ OnDeveloperClick (:926) بفتح رابط GitHub مع تراجع آمن.
- **BuildStatusBar (:941-986):** StatusStrip بعناصر: المستخدم، الجهاز، «آخر نسخة» (_statusBackup)، «تنبيهات: N» (_statusAlerts بلون StatusWarn ونقر يفتح alerts)، المحرك النشط (قراءة فقط)، «الاتصال» (_statusConnection)، الساعة (_statusClock) — فواصل Spacer بينها.
- **RefreshAlertsCounter (:988-1014):** Never-throw؛ Toast عند زيادة العدد.
- **ShowAlertToast (:1015-1030):** FrmAlertToast أسفل يسار منطقة العمل (`area.Left + 12`).
- **الخروج:** OnLogoutClick (:1033) بتأكيد + `UserBLL.Logout()` + `UserLoggedOut`؛ OnFormClosingUserCheck (:1069-1088) بتأكيد + تسجيل خروج إن كان مصادقًا.

### 1.2 المشكلات التصميمية المرصودة

1. كثافة بصرية في شريط الحالة (7 عناصر + فواصل نصية `'            '` بدل Spacer حقيقي — كومِيت سابق استخدم فواصل نصية).
2. كتلة العلامة في القائمة والتنبيهات تعمل، لكن التسلسل البصري (Header ↔ InfoBar ↔ Tabs) يحتاج توحيد هوامش وألوان من رموز Theme فقط.
3. شريط التبويبات سليم وظيفيًا لكن حدّه/الحواف غير منسقة مع PageBackColor.
4. لا مشكلة تخطيط بنيوية — **المساحة محدودة التغيير لأن الفئة MDI parent**.

### 1.3 التخطيط المقترح (فقط بعد الاعتماد)

- توحيد ألوان/حدود InfoBar وTabs وStatusBar على رموز Theme الحالية (ToolbarColor/PageBackColor/HeaderColor) — بلا رموز جديدة إلا إن اقتضى الأمر عرضها كنقطة مستقلة.
- استبدال الفواصل النصية `'            '` في BuildStatusBar بـ`ToolStripStatusLabel` مع `Spring=false` بعرض ثابت أو `ToolStripSeparator` — تحسين عرضي بحت لا يغيّر الحقول ولا ترتيبها.
- هامش داخلي موحّد لعناصر القائمة عبر قيم Theme (لا أرقام جديدة متفرقة).
- **لا تغيير في:** بنية القوائم، المجموعات، الاختصارات، شروط الإظهار، التبويبات، المنطق.

### 1.4 ما لا يُمس حرفيًا (عقد الفئة)

- NavItem ids ومفاتيح الصلاحيات (Perms/AnyPermitted) واختصارات Ctrl+D1…D8 وF5/F6/F7 وCtrl+W.
- منطق `HideUnauthorizedAndEmpty` (عرضي فقط — الإنفاذ في BLL) و`CollectNavLinks` وTag=NavItem/Tag=Form.
- بوابة الترخيص في OnShown وTick؛ مؤقت 60 ثانية وترتيب مهامه.
- ShowForm (نسخة واحدة بنوع+Tag، Maximized)؛ OpenModule switch كاملًا.
- Never-throw في RefreshInfoBar/RefreshBackupStatus/RefreshClock/UpdateConnectionStatus/RefreshAlertsCounter.
- S-01 داخل FrmMain غير موجود — لكن OnFormClosingUserCheck وOnLogoutClick بتدفقهما الحرفي.
- الدخول بـMDI: لا `RightToLeftLayout` على FrmMain نفسها — حاويات RTL صريحة فقط.

### 1.5 المخاطر

- تعديل BuildStatusBar يلامس عناصر تُحدَّث من دورة الـ60 ثانية — التغيير يجب أن يقتصر على الحاويات/الفواصل لا على الحقول `_status*` المشار إليها في أماكن أخرى.
- أي لمس لـBuildTabs يعرض سلوك المزامنة للخطر — يُقيَّد بالتغيير الجمالي في TabsDrawItem فقط.

---

## 2. البند 7-ب — FrmLogin (133 سطرًا)

### 2.1 الحالة الحالية

- FixedDialog ثابت 400×230 مع `Theme.ApplyMinimumSize(this)` (:29)؛ رأس `Theme.StyleHeader` Dock=Top بنص «Modern Time».
- **إحداثيات مطلقة:** lblUser (30,70)، _txtUsername (150,67) 220×26، lblPassword (30,110)، _txtPassword (150,107)، _btnLogin (150,160) 105×34 بخلفية HeaderColor يدوية، _btnClose (265,160).
- `RightToLeft.No` على حقلَي الإدخال (أسماء مستخدم/كلمات مرور لاتينية) — قرار صحيح يُحفظ.
- AcceptButton/CancelButton مضبوطان (:82-83).
- **OnLoginClick (:85-133):** `UserBLL.Login`؛ مسح الحقل؛ **S-01:** `MustChangePassword == true` يفرض FrmChangePassword حاجبًا ويرفض الدخول إن لم يُنجَز التغيير (:92-110)؛ ترحيب ثم DialogResult=OK؛ BusinessException → رسالة؛ غير متوقع → Logger + رسالة عامة.

### 2.2 المشكلات

1. إحداثيات مطلقة — الشاشة الوحيدة في النطاق التي ما زالت بلا حاويات تخطيط.
2. زر الدخول مصمم يدويًا (HeaderColor + Flat) بدل `Theme.StylePrimaryButton` — ازدواجية مع نظام التصميم.

### 2.3 التخطيط المقترح

- TableLayoutPanel عمودان (Label/Control) + صف أزرار، داخل Padding موحّد — نفس الشكل البصري النهائي تقريبًا دون انزياح عند تغيير الخط/الـDPI.
- الأزرار: `Theme.StylePrimaryButton` للدخول و`Theme.StyleSecondaryButton` للإغلاق (إن وُجدت الأنماط بالفعل في Theme.cs — تأكيد قبل التنفيذ).

### 2.4 ما لا يُمس حرفيًا

- تدفق S-01 بالكامل (FrmChangePassword(enteredPassword)، MustStillChangePassword، ClearSession، الرسائل الحرفية).
- `RightToLeft.No` على الحقلين؛ AcceptButton/CancelButton؛ سلوك `_txtPassword.Clear()` بعد المحاولة.
- المقبض: UserBLL/Login حصرًا — لا لمس BLL.

### 2.5 المخاطر

- إعادة التخطيط قد تغيّر Tab order إن أُعيد ترتيب الإضافة إلى Controls — يُحفظ ترتيب الإضافة نفسه أو يُضبط TabIndex صراحة.

---

## 3. البند 7-ج — FrmSplash (215 سطرًا)

### 3.1 الحالة الحالية

- FormBorderStyle.None، 560×360، CenterScreen؛ `SplashDurationMs = 15000` (:17).
- تخطيط **Dock كامل**: title (Fill) + subtitle/lastBackup/license/loadingLabel (Bottom متتالية) + ProgressBar 10px + versionBand 30px بخلفية HeaderBandDark + _logoPanel 96px (Top، BufferedPanel مزدوج التخزين :22-30).
- **مؤقت واحد 50ms** (:117-121) يقود: دوران الحلقة (PaintLogo بقوسين AntiAlias)، نقاط «جارٍ التحميل»، تعبئة Progress، الإغلاق عند 15 ثانية.
- DescribeLastBackup (:175-190) وDescribeLicense (:192-208): Never-block — فشل = «لا يوجد سجل»/فراغ.

### 3.2 المشكلات

- لا مشاكل بنيوية؛ الشاشة الأكثر التزامًا بالتصميم الحالي. تحسين محتمل فقط: دقة الرسم عند DPI أعلى (حجم الأيقونة/القوس 44/30 ثابتان).

### 3.3 التخطيط المقترح

- **تغيير شبه صفري.** إن تم شيء: تمرير قيم الرسم عبر `Theme.Scale(...)` (محرك PHASE 03) داخل PaintLogo — تحسين جمالي فقط، الدuration والسلوك لا يُمسان.

### 3.4 ما لا يُمس حرفيًا

- 15 ثانية، المؤقت الواحد، BufferedPanel، PaintLogo، DescribeLastBackup/DescribeLicense بترتيبهما داخل الشاشة، versionBand بإصدار التجميع.

---

## 4. البند 7-د — FrmModuleHome (186 سطرًا)

### 4.1 الحالة الحالية

- MDI child: `Theme.Apply(this, false)` (:42)؛ 1150×620.
- رأس StyleHeader + FlowLayoutPanel حاوية (TopDown، WrapContents=false، AutoScroll، Padding 12/10).
- **BuildTaskLinks (:119-156):** يمشي `CollectNavLinks` على قائمة الفرع الممرر من FrmMain — رؤية الروابط = القائمة حرفيًا (مصدر حقيقة واحد)؛ LinkLabel (HoverUnderline، LinkColor=HeaderColor، Active=StatusWarn) → `_main.OpenModule(target)`؛ حالة فراغ صريحة.
- **LoadAlerts (:161-186):** AlertsBLL.Summary() مصفّاة بـ_moduleIds؛ لون حسب Severity (bad→StatusBad)؛ حالة فراغ/فشل صريحة؛ Never-throw.

### 4.2 المشكلات

1. LinkLabel عربي بHoverUnderline — بصريًا أضعف من أزرار/بطاقات نظام التصميم.
2. لا بطاقات ملخصات رغم توفر BuildSummaryCard في المعرض (PHASE 05).

### 4.3 التخطيط المقترح

- تحويل روابط المهام إلى أزرار ثانوية بنمط Theme (أو إبقاء LinkLabel مع تحسين مسافات) — **يُعرض خياران للمالك في التنفيذ**.
- إبقاء بنية الحاويات كما هي (سليمة)؛ التنبيهات تبقى قائمة نصية بألوان StatusBad/StatusWarn.

### 4.4 ما لا يُمس حرفيًا

- مسار CollectNavLinks كاملًا (أي تغيير هنا يكسر تطابق الصلاحيات مع القائمة)؛ تصفية التنبيهات بـModuleId؛ استدعاءات OpenModule؛ حالة الفراغ والفشل؛ `Theme.Apply(this, false)`.

---

## 5. معايير القبول لكل بند (عند التنفيذ لاحقًا)

1. Build Release أخضر في CI (النافذة الوحيدة للتحقق الآلي هنا — كود DEBUG لا يُترجم في CI).
2. diff لكل كومِيت: صفر تغيير خارج ملف الشاشة المستهدفة (وTheme.cs فقط إذا اقتضى التصميم رمزًا جديدًا معلَنًا).
3. صفر تغيير في: ids، مفاتيح الصلاحيات، الاختصارات، نصوص الرسائل، استدعاءات BLL/DAL، سلوك الإظهار/الإخفاء.
4. فحوص ما بعد الكتابة: BOM (FrmMain بـBOM؛ البقية بلا)، توازن الأقواس، `#if/#endif`، مسح C#5 (`$"` وexpression-bodied).
5. تحقق بصري عند المالك من استوديو PHASE 05 (ترجمة Debug) — الشاشات الأربع ضمن القائمة، مقارنة قبل/بعد.

## 6. بنود التنفيذ المعروضة — بانتظار الموافقة

| البند | النطاق | الحالة |
|---|---|---|
| **7-أ** | FrmMain — توحيد بصري (InfoBar/Tabs/StatusBar) بلا مساس بالعقد الوظيفي (§1.4) | بانتظار الموافقة |
| **7-ب** | FrmLogin — TableLayoutPanel بدل الإحداثيات المطلقة + أنماط أزرار Theme، حفظ S-01 حرفيًا | بانتظار الموافقة |
| **7-ج** | FrmSplash — تغيير شبه صفري: Scale للرسم الداخلي فقط | بانتظار الموافقة |
| **7-د** | FrmModuleHome — روابط المهام بأزرار Theme أو LinkLabel محسّن (خياران) | بانتظار الموافقة |

**لا فجوة وظيفية مكتشفة في المسح:** كل ما ورد أعلاه توثيق لما هو موجود؛ لا يوجد أي تعديل منطق مقترح ضمن PHASE 07.
