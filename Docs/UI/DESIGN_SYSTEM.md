# DESIGN_SYSTEM — ModernTime UI (PHASE 02)

> **المصدر:** تنفيذ المرحلة الثانية (UI Architecture & Design System) من ماستر برومبت تحويل الواجهات. الأساس: `Theme.cs` كما كان + طبقة رموز مشتقة. **القرارات المعتمدة من المالك (2026-12-19):** ① FlaUI معتمدة للاختبار البصري (تنفيذها في المرحلة 06)، ② DPI: المُنفِّذ اختار **System-aware** (الأنسب لـWinForms على .NET Framework 4.8 — دعم Per-Monitor v2 فيه محدود)، تنفيذها في المرحلة 03، ③ **Dark Theme مؤجَّل**، ④ ترتيب إعادة التصميم من شاشات P1 معتمد.

---

## 1. ما نُفِّذ في هذه المرحلة (وحدة واحدة — كومِيت واحد)

**نقل كل الانحرافات اللونية/الخطية إلى رموز مركزية في Theme دون تغيير أي قيمة بصرية:**

- **21 رمز لون جديد** في `Theme` (قيم RGB مطابقة حرفيًا للم literals التي استُبدلت) + الرموز العشرة القائمة.
- **42 استخدامًا** لألوان literal في 15 ملف شاشة/مكوّن استُبدل برموز Theme (منها 3 قيم كانت مطابقة أصلًا لرموز قائمة: BodyTextColor، MutedTextColor، HeaderColor).
- **2 انحراف خطي** (`new Font(Theme.Font(...), Bold)`) استُبدلا بـ`Theme.FontBold(size)` الجديدة.
- **المتبقي المقصود:** استدعاء `FromArgb` واحد فقط خارج Theme — طبقة شفافية `FromArgb(70, Theme.HeaderTextMuted)` في FrmSplash، قيمته مشتقة من رمز Theme الآن.

### الرموز الجديدة (بالدور)

| المجموعة | الرموز |
|---|---|
| أسطح الترويسة | `HeaderTextMuted` (214,226,244)، `HeaderTextSubtle` (178,198,226)، `HeaderBandDark` (33,68,122) |
| حالات صفوف الجداول | `RowBadBackground` (250,235,235)، `RowWarnBackground` (253,246,230) |
| الرسوم البيانية | `ChartTextColor` (60,72,90)، `ChartAxisLabelColor` (150,158,170)، `ChartLabelText` (110,120,135)، `RuleLineColor` (210,218,228)، `ChartBarOk/Bad/Info` |
| حالات نصية | `StatusDemoText`، `StateLockedText` (160,60,20)، `StateUnlockedText` (20,110,60)، `LicenseValueText` |
| تنقل | `NavOutlineColor` (120,120,120)، `NavIdleText` (55,65,80) |
| سطح/طباعة | `PhotoPlaceholderBack` (244,246,250)، `PrintBoxText` (60,70,85)، `PrintSubHeaderText` (90,100,115) |
| خطوط | `FontBold(float)` — وزن عريض بنفس عائلة Cairo/Segoe |

## 2. قواعد النظام (ملزمة لكل شاشة جديدة ومحوَّلة)

1. **لا `Color.FromArgb` ولا `new Font` داخل شاشات** — كل لون/خط من `Theme`. (الماسح الآلي يتحقق: المسموح الوحيد طبقات الشفافية فوق رمز Theme).
2. ألوان الحالات: `StatusOk/Warn/Bad/Info` للشارات والنصوص، `RowBadBackground/RowWarnBackground` لخلفيات الصفوف.
3. الطباعة تمر عبر `PrintSubHeaderText`/`PrintBoxText`/`RuleLineColor` — ألوان ثابتة للورق لكنها مركزية.
4. `Apply(form)` للحوارات (RTL+mirror) و`Apply(form, false)` للـMDI — قاعدة صلبة (درس v2.4.2).
5. C# 5 حرفي — كل الرموز properties/methods بسيطة متوافقة.

## 3. بنية Dark Theme المؤجَّلة (جاهزية دون تفعيل)

قرار المالك: التأجيل. البنية الحالية تخدم القرار: **كل الألوان properties في `Theme`** — تفعيل Dark لاحقًا يعني تحويل هذه الـproperties إلى قراءة من كائن palette نشط (Light/Dark) دون لمس أي شاشة، لأن صفر استخدامات literal بقي في الشاشات. لا يُنفَّذ شيء من هذا الآن.

## 4. ما لم يُنفِّذ في هذه المرحلة (محجوز لمراحلها)

- سياسة AutoScaleMode/DPI (System-aware) → المرحلة 03.
- محرك التخطيط المتجاوب وتحويل الإحداثيات → المرحلة 03.
- مكتبة المكونات (Icon/Success Button، Search Input، Searchable Grid…) → المرحلة 04.
- FlaUI والاختبار البصري → المرحلة 06 (معتمدة).

## 5. التحقق المنفذ

- ماسح آلي بعد التعديل: **0** استخدام `Color.FromArgb` خارج Theme/MenuIcons عدا طبقة الشفافية المشتقة، **0** `new Font` خارج Theme.
- تحقق آلي مطابق: كل RGB literal محذوف من الشاشات له رمز Theme بنفس القيمة (مطابقة ثلاثيات كاملة).
- كل ملف معدَّل بحالة BOM الأصلية (Theme/FrmMain/FrmReports بـBOM، البقية بدون).
- **لم يُشغَّل التطبيق هنا** — البوابة الفعلية: بناء CI (يُرصد بعد الدفع) ثم اختبار حي على جهاز المالك (لا تغيير بصري متوقع إطلاقًا — القيم مطابقة).
