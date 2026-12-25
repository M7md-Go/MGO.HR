# UI_PROJECT_AUDIT — ModernTime UI (PHASE 01)

> **المصدر:** فحص ساكن كامل للمستودع عند كومِيت `9455e30` (v2.4.2) على فرع `vibe/moderntime2-phase1-audit-5a98c5`. تاريخ الفحص: 2026-12-19. **لا توجد بيئة تشغيل .NET في بيئة العمل الحالية — هذا تحليل ساكن للكود، ولم يُشغَّل التطبيق ولم تُلتقط أي لقطات.** كل الأرقام مأخوذة من ماسح آلي على `HR.UI/UI/*.cs` ومن قراءة مباشرة للملفات.

---

## 1. بنية الحل (Solution)

`ModernTime.sln` — ثمانية مشروعات .NET Framework 4.8 (C# 5 حرفي — لا `LangVersion` في ملفات csproj، والقاعدة تعاقدية):

| المشروع | الدور | علاقته بالواجهات |
|---|---|---|
| HR.Entities | كيانات البيانات (POCO) | تُستهلك في الربط |
| HR.Helpers | أدوات مساعدة | — |
| HR.DAL | الوصول للبيانات (Jet/OleDb + PostgreSQL/Npgsql) | لا تعتمد عليه الواجهة مباشرة إلا عبر BLL |
| HR.BLL | منطق الأعمال + بوابات الصلاحيات | **الواجهة تستدعيها حصرًا** |
| HR.Services | خدمات النظام | عبر BLL |
| HR.UI | **كل طبقة الواجهات** | موضوع هذا التدقيق |
| HR.Tests | اختبارات | — |
| LicenseStudio | أداة الترخيص المستقلة | — |

**المراجع المرجعية لمشروع HR.UI (مثبتة من csproj):** BCL فقط — `System`, `System.Configuration`, `System.Core`, `System.Data`, `System.Drawing`, `System.Windows.Forms`. **صفر مكتبات خارجية** (لا DevExpress، لا Syncfusion، لا Npgsql إضافية على مستوى UI).

## 2. طريقة بناء الواجهات (أهم اكتشاف معماري)

- **100 ملف `.cs` في `HR.UI/UI/` بمجموع 32,258 سطرًا** — **صفر ملفات Designer، صفر ملفات `.resx`**. كل النوافذ تُبنى برمجيًا بالكامل داخل الكود.
- 4 ملفات `partial` (أجزاء `FrmMonthlySchedule` ×3 + `FrmModuleHome`).
- نتيجتان معماريتان مباشرتان:
  1. **لا يوجد مصمم Visual Studio** — أي تغيير تخطيط يعني كتابة كود C# مباشرة، وهذا يجعل إعادة التصميم آمنة نسبيًا (لا تعارض designer-generated) لكنه يعني أيضًا أن كل شاشة تحتاج قراءة كاملة قبل تعديل.
  2. **نقطة تحكم مركزية موجودة بالفعل**: `Theme.Apply(form)` — معظم الشاشات (90 من 100 تقريبًا) تستدعيها، وهي موضع التدخل الطبيعي لأي إطار موحد.

## 3. تصنيف النوافذ (من الماسح الآلي — جدول التفصيل في SCREEN_INVENTORY.md)

| الصنف | العدد | الوصف |
|---|---|---|
| MDI-Shell | 1 | `FrmMain` (1087 سطرًا) — IsMdiContainer، MenuStrip تنقل، TabControl يعكس MdiChildren |
| MDI | 52 | تُفتح داخل الهيكل عبر `OpenModule` → `ShowForm` |
| Dialog | 32 | تُفتح `ShowDialog` من فاتح موثق |
| Startup | 2 | `FrmSplash` + `FrmLogin` |
| Helper/Component | 13 | Theme, MenuIcons, ListScreens, BarChartPanel, DatabaseSetupPanel, GridPrintHelper, EmployeeResolve, UserNames, PrintProfile/PrintOptions, ReasonDialog, FrmAlertToast, FrmPreviewHost |

- **53 NavItem** في `FrmMain` موصولة بالصلاحيات عبر آلية `StoreAndMenu`/`StoreGroup` مع إخفاء غير المصرَّح به.
- **6 صفحات هبوط** `FrmModuleHome` (نمط «module landing» داخل MDI).
- `ShowForm`: فتح **أحادي المثيل** (type + Tag) — تفعيل النافذة الموجودة بدل فتح مكرر.
- 77 استدعاء `ShowDialog` عبر 100 ملف؛ 35 ملفًا هي فاتحة حوار موثقة.

## 4. نظام التصميم القائم (Theme.cs — 456 سطرًا)

`HR.UI/UI/Theme.cs` هو **بذرة Design System ناضجة بالفعل**، ويشمل:

- **ألوان مسماة:** `HeaderColor` (43,87,154 كحلي)، `SurfaceColor`، `PageBackColor` (246,248,251)، `BorderColor`، `MutedTextColor`، `StatusOk/Warn/Bad`.
- **طباعة:** 5 أحجام Segoe UI (12 / 11 / 9.75 / 9.5 / 9).
- **مسافات:** `SpaceSmall` 8 / `SpaceMedium` 12 / `SpaceLarge` 16 / `HeaderHeight` 44.
- **مكونات:** `StylePrimaryButton` / `StyleSecondaryButton` / `StyleDangerButton` / `StyleCard` / `BuildSummaryCard` / `StyleTabs` / `StyleFieldLabel` / `StyleInput` / `StyleHeader` / `StyleGrid` / `StyleStatusColumn` / `StatusPillColor` / `ShowError` / `ShowInfo` / `ShowWarn` / `ShowConfirm` / `RunBusy` / `BindDictionary`.
- **التطبيق:** `Apply(form)` = RTL + mirror كامل؛ **`Apply(form, mirrored=false)` للنوافذ MDI** — `WS_EX_LAYOUTRTL` غير مدعوم لنوافذ MDI الأبناء (موثق في الكود نفسه، وهو أصل إصلاح v2.4.2 للشاشتين غير المرئيتين).
- **حدود القائم:** Light فقط (لا Dark)، لا حفظ تفضيلات مستخدم، لا نظام مقاسات تفاعلي مع DPI.

**انحراف عن النظام (مقاس آليًا):** 39 استخدام `Color.FromArgb` خارج `Theme.cs`/`MenuIcons.cs` (الأعلى: GridPrintHelper 8، FrmSplash 7، BarChartPanel 6، FrmDashboard 5)؛ و2 `new Font` خارج Theme. هذه نقاط عدم اتساق قابلة للإحصاء والحصر — ليست تقديرية.

## 5. وضعية التخطيط (Layout) — الأرقام الحقيقية

| المقياس | العدد (إجمالي 100 ملف) | القراءة |
|---|---|---|
| `Location` | 369 | هيمنة الإحداثيات الثابتة |
| `Size` | 277 | هيمنة الأحجام الثابتة |
| `Dock` | 339 | استخدام حقيقي واسع (مطمئن) |
| `FlowLayoutPanel` | 67 | توزيع انسيابي موجود |
| `TableLayoutPanel` | 10 | في 4 ملفات فقط: FrmDashboard, FrmEmployeeFile, FrmLicense, FrmPrintSettings |
| `Anchor` | 8 | شبه غائب |
| `AutoScroll` | 5 | شبه غائب |
| `MinimumSize` | 1 ملف | — |
| `AutoScaleMode` | **0** | **صفر وعي تلقائي بالتحجيم** |
| DataGridView | 134 | الجداول هي مركز البيانات في كل الشاشات تقريبًا |

**الاستنتاج:** الوضع الحالي «هجين»: حاويات Dock/FLP واسعة الاستخدام، لكن 369 Location + 277 Size ثابتة تعني أن التفاعل مع تغيّر حجم النافذة غير مضمون، وغياب AutoScaleMode كليًا يعني سلوكًا غير محدد عند DPI مختلف.

## 6. مشاكل DPI وRTL (مثبتة من الكود)

- **DPI:** لا `app.manifest`، لا `SetProcessDPIAware`، لا `AutoScaleMode` في أي ملف. التطبيق يعمل حاليًا بقياس 96 DPI الافتراضي؛ على شاشات 125%/150% يوسَّط Windows الإطار (Bitmap Stretching) — يظهر مشوشًا.
- **RTL:** 104 استخدامًا لخصائص RTL في الكود، و`Theme.Apply` يوحد الاتجاه. القاعدة الحاكمة الموثقة في الكود: النوافذ MDI بلا mirror (`Apply(form, false)`) والاتجاه يأتي من الحاويات — أي إعادة تصميم يجب أن تحافظ على هذه القاعدة.
- **Screen.PrimaryScreen** مستخدم في 3 ملفات فقط — لا تكيف مع الشاشة الفعلية.

## 7. طريقة تشغيل الشاشات واختبارها (الوضع الحالي)

- نقطة الدخول: `HR.UI/Program.cs` — معالجات استثناء عامة، ثم بوابة التشغيل الأول (إعداد قاعدة البيانات عند غياب التكوين المحفوظ).
- **أصل معاينة موجود سلفًا:** وسيط `/preview` (DEBUG فقط) يفتح `FrmPreviewHost` — حلقة معاينة للنوافذ البرمجية مع bootstrap بيانات، **مستثنى من إصدار Release بـ`#if DEBUG`**. هذه البذرة هي الأساس الطبيعي لـVisual Preview Studio (المرحلة 05) لكنها تفتقر لـ: لقطات، فحص حدود، مقارنات قبل/بعد، اختيار استبانة.
- **التشغيل الفعلي (اختبار حي) يتطلب:** Windows + .NET Framework 4.8 + قاعدة Jet/Access أو PostgreSQL — غير متاح في بيئة العمل الحالية؛ الاختبار الحي حكر على جهاز المالك.

## 8. جاهزية Responsive — الحكم

**غير جاهزة حاليًا كنظام، لكنها ليست انطلاقًا من الصفر.** الأساسات موجودة (339 Dock، 67 FLP، Theme مركزي، 90+ شاشة تمر عبر Theme.Apply) — ما ينقص: توحيد الحاويات بدل الإحداثيات الثابتة، AutoScaleMode/DPI policy، وعمود فقري للاختبار البصري. التفصيل الكامل في `RESPONSIVE_READINESS_REPORT.md`.

## 9. متطلبات بيئة المعاينة (للمرحلات القادمة)

1. تطوير `FrmPreviewHost` الحالي إلى ModernTime UI Preview Studio (معرض مكوّنات، اختيار استبانة، RTL toggle، لقطات، قبل/بعد) — داخل `#if DEBUG` كي لا يمس إصدار الإنتاج.
2. بيانات تجريبية آمنة (قاعدة تجريبية) لعرض الشاشات المعتمدة على قاعدة البيانات — دون لمس البيانات الحقيقية.
3. أتمتة بصرية: **FlaUI** هي الخيار المعياري لأتمتة WinForms لكنها **مكتبة خارجية تحتاج موافقة المالك صراحة** (البديل: فحص حدود داخلي عبر `Bounds`/`RectangleToScreen` بلا مكتبات).

## 10. قيود الحاكمية المُلتزَم بها في هذا التدقيق

- لا تعديل أي ملف كود في PHASE 01 — هذا التدقيق ساكن 100%.
- لا حذف وظائف، لا تغيير قواعد عمل/صلاحيات/منطق إجازات/ورديات/تقارير، لا تعديل بنية قواعد البيانات.
- C# 5 حرفي — أي بناء نحوي أحدث ممنوع.
- لا مكتبات خارجية دون موافقة المالك.
- لا ادعاء اختبارات لم تُنفذ — كل ما هنا تحليل ساكن، والاختبار الحي على جهاز المالك.

## 11. الخلاصة التنفيذية

بنية UI واحدة (HR.UI) بـ32,258 سطرًا برمجية بالكامل، بنظام تصميم مركزي ناشئ (Theme) يغطي 90%+ من الشاشات، بلا مصمم وبلا DPI awareness، بوضعية تخطيط هجينة (Dock واسع مقابل ~650 إحداثيًا ثابتًا)، وبأصل معاينة DEBUG جاهز للتطوير. مسار التحول ممكن دون مساس بالمحرك أو منطق الأعمال، بشرط القرارات المعمارية الثلاثة المعروضة في نهاية تقرير المرحلة (FlaUI، DPI policy، نطاق Dark Theme).
