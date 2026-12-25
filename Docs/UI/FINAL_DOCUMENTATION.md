# FINAL DOCUMENTATION — ModernTime UI Redesign

> **Phase 10 — التوثيق النهائي.** ملخص شامل لنظام الواجهة بعد إتمام المراحل 01–08.
> **التاريخ:** 2026-12-25 | **الفرع:** `vibe/moderntime2-phase1-audit-5a98c5`

---

## 1. نظرة عامة

نظام الواجهة في ModernTime مبني على WinForms مع دعم كامل للعربية RTL.
النظام موحّد عبر فئتين مركزيتين:

| الفئة | الملف | الدور |
|---|---|---|
| `Theme` | `HR.UI/UI/Theme.cs` | نظام التصميم: الألوان، الخطوط، الأساليب، الحوارات |
| `UiComponents` | `HR.UI/UI/Components/UiComponents.cs` | مكوّنات مركّبة قابلة لإعادة الاستخدام |
| `ListScreens` | `HR.UI/UI/ListScreens.cs` | أنماط الشاشات القائمة (عدّاد، حالة فارغة) |
| `MenuIcons` | `HR.UI/UI/MenuIcons.cs` | 41 أيقونة GDI+ مرسومة بالكود |

---

## 2. نظام التصميم (Theme)

### 2.1 الألوان (Color Tokens)

| المجموعة | الرموز |
|---|---|
| الأساسي | `HeaderColor` (43,87,154) — أزرق رئيسي |
| النصوص | `HeaderTextColor` (أبيض), `BodyTextColor` (45,55,70), `MutedTextColor` |
| الأسطح | `SurfaceColor` (أبيض), `PageBackColor`, `ToolbarColor`, `BorderColor` |
| الدلالية | `StatusOk` (أخضر), `StatusWarn` (برتقالي), `StatusBad` (أحمر), `StatusInfo` |
| صفوف الجداول | `RowAlternateColor`, `RowBadBackground`, `RowWarnBackground` |
| الرسوم البيانية | `ChartBarOk/Bad/Info`, `ChartTextColor`, `RuleLineColor` |
| متنوعة | `HeaderTextMuted`, `StateLockedText`, `LicenseValueText`, `NavIdleText` |

> **القاعدة:** لا `Color.FromArgb` داخل الشاشات — كل الألوان من `Theme`.

### 2.2 الخطوط

| الطريقة | الاستخدام |
|---|---|
| `Theme.Font(size)` | Cairo عند التوفر، وإلا Segoe UI |
| `Theme.FontBold(size)` | نفس العائلة بوزن عريض |
| `Theme.TitleFont()` | عناوين الشاشات (12f) |
| `Theme.SectionFont()` | عناوين الأقسام (10f) |
| `Theme.BodyFont()` | النص العادي (9.75f) |
| `Theme.GridFont()` | نص الشبكة (9.5f) |
| `Theme.SmallFont()` | نص صغير (8.75f) |

### 2.3 أساليب المكوّنات

| الطريقة | الوظيفة |
|---|---|
| `Apply(Form[, bool])` | تطبيق RTL + الخط + إزالة الأيقونة الافتراضية |
| `ApplyMinimumSize(Form)` | حد أدنى للحجم مع DPI scaling |
| `StyleHeader(Panel)` | ترويسة زرقاء 44px |
| `StyleGrid(DataGridView)` | شبكة موحّدة: رؤوس زرقاء، تظليل، حالة فارغة |
| `StyleStatusColumn(grid, name)` | تلوين عمود الحالة بكبسولات |
| `StylePrimaryButton` / `StyleSecondaryButton` | أزرار أساسية/ثانوية |
| `StyleSuccessButton` / `StyleDangerButton` | أزرار نجاح/تحذير |
| `StyleIconButton` | زر أيقونة 28×28 |
| `StyleCard(Panel)` | بطاقة بحد وفاتح |
| `BuildSummaryCard(title, value, tone)` | بطاقة ملخص |
| `StyleTabs(TabControl)` | تبويبات موحّدة |
| `StyleFieldLabel` / `StyleInput` / `StyleSearchInput` / `StyleMultilineInput` | حقول الإدخال |

### 2.4 الحوارات والرسائل

| الطريقة | الوظيفة |
|---|---|
| `ShowError(msg)` / `ShowInfo(msg)` / `ShowWarn(msg)` | رسائل RTL موحّدة |
| `Confirm(msg)` | حوار تأكيد (نعم/لا، الافتراضي «لا») |
| `RunBusy(gate, work)` | مؤشر انتظار + تعطيل الزر أثناء التنفيذ |

### 2.5 DPI وLayout

| الطريقة | الوظيفة |
|---|---|
| `DpiScale` | عامل مقياس DPI الحالي |
| `Scale(px)` | تحويل بكسل حسب DPI |
| `EnableOverflowScroll(Form)` | تمرير عند تجاوز المحتوى |

---

## 3. المكوّنات المركّبة (UiComponents)

| المكوّن | الوظيفة |
|---|---|
| `CreateSearchBox(onSearch)` | صندوق بحث موحّد مع مؤقت 350ms |
| `AttachGridFilter(grid, source)` | فلترة عميلة لـ DataGridView |
| `FilterGrid(grid, text)` | تطبيق الفلترة |
| `SetPlaceholder(box, text)` | تنويه الصلاحية (cue banner) |

---

## 4. أنماط الشاشات (ListScreens)

| المكوّن | الوظيفة |
|---|---|
| `CreateCountLabel()` | عدّاد «N سجل» في شريط الأدوات |
| `UpdateCount(label, count)` | تحديث العدّاد |
| `CreateEmptyLabel(message)` | رسالة حالة فارغة |
| `UpdateEmpty(label, grid, count)` | إظهار/إخفاء الرسالة الفارغة |

---

## 5. الأيقونات (MenuIcons)

41 أيقونة إجرائية 16×16 مرسومة بـ GDI+ (بلا ملفات خارجية).
الوصول: `MenuIcons.For("name")` — الأسماء مثل `license`, `backup`, `users`, etc.

---

## 6. قواعد الاستخدام الملزمة

1. **لا SQL في UI** — كل البيانات عبر BLL.
2. **لا ألوان/خطوط حرفية** — كل شيء من `Theme`.
3. **أزرار الكتابة معطّلة (Disabled) وليس مخفية** حسب الصلاحية.
4. **كل عملية تدميرية** تمر عبر `Theme.Confirm` ثم حارس BLL.
5. **كل عملية ثقيلة** تمر عبر `Theme.RunBusy`.
6. **MDI children** تستخدم `Theme.Apply(this, false)` (بلا mirroring).
7. **الحوارات** تستخدم `Theme.Apply(this)` (مع mirroring).
8. **FlowLayoutPanel** في RTL: `FlowDirection.LeftToRight` (RTL موروث يعكس أصلًا).

---

## 7. شجرة المشاريع

```
HR.UI/
├── UI/
│   ├── Theme.cs              ← نظام التصميم
│   ├── Components/
│   │   └── UiComponents.cs   ← مكوّنات مركّبة
│   ├── ListScreens.cs        ← أنماط القوائم
│   ├── MenuIcons.cs          ← أيقونات GDI+
│   ├── GridPrintHelper.cs    ← طباعة الشبكات
│   ├── EmployeeResolve.cs    ← حلّ الموظف الموحّد
│   ├── UserNames.cs          ← أسماء المستخدمين للعرض
│   └── Frm*.cs               ← ~65 نافذة (MDI + Dialog)
```

---

## 8. حالة المراحل

| المرحلة | الحالة |
|---|---|
| 01 — Audit | ✅ |
| 02 — Design System | ✅ |
| 03 — Layout Engine | ✅ |
| 04 — Components | ✅ |
| 05 — Preview Studio | ✅ |
| 06 — Visual Testing | ✅ |
| 07 — Main Screens | ✅ |
| 08 — All Screens | ✅ |
| 09 — Regression Testing | ⏳ يحتاج Windows |
| 10 — Final Docs & Release | 🔄 الحالي |

---

## 9. القرارات المعلّقة (تحتاج مالك المستودع)

1. **وسم الإصدار** — إنشاء tag `v*` سيُطلق Release تلقائيًا عبر CI.
2. **Dark Theme** — مؤجّل.
3. **Per-Monitor v2 DPI** — مؤجّل (System-aware حاليًا).
