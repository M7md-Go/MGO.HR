# UI_COMPONENT_INVENTORY — ModernTime UI (PHASE 01)

> **المصدر:** ماسح آلي على `HR.UI/UI/*.cs` (100 ملف / 32,258 سطرًا) + قراءة مباشرة، عند كومِيت `9455e30` (v2.4.2). **عدادات كل ملف على حدة في SCREEN_INVENTORY.md؛ هذا المستند يجمع المكوّنات المشتركة وعدادات الأدوات الكلية.**

---

## 1. نظام التصميم المركزي: `Theme.cs` (456 سطرًا — HR.UI/UI)

### 1.1 الألوان (Color System)

| الخاصية | القيمة (RGB) | الاستخدام |
|---|---|---|
| `HeaderColor` | 43, 87, 154 | الكحلي المؤسسي — ترويسات وأشرطة رئيسية |
| `SurfaceColor` | — | خلفيات البطاقات والأسطح |
| `PageBackColor` | 246, 248, 251 | خلفية الصفحة الفاتحة |
| `BorderColor` | — | حدود البطاقات والحقول |
| `MutedTextColor` | — | النصوص الثانوية |
| `StatusOk` / `StatusWarn` / `StatusBad` | — | حالات النجاح/التحذير/الخطأ |
| `StatusPillColor(...)` | — | تلوين شارات الحالة في الجداول |

### 1.2 الطباعة (Typography)

خمسة أحجام Segoe UI مركزية: **12 / 11 / 9.75 / 9.5 / 9** (عناوين / نصوص / نصوص ثانوية / جداول / إدخالات). لا `new Font` مطلوب خارج Theme إلا في حالتين منحرفتين (انظر §4).

### 1.3 المسافات (Spacing)

`SpaceSmall` = 8، `SpaceMedium` = 12، `SpaceLarge` = 16، `HeaderHeight` = 44.

### 1.4 المكونات المُنسَّقة (Component Styling API)

| المجموعة | الدوال |
|---|---|
| أزرار | `StylePrimaryButton`, `StyleSecondaryButton`, `StyleDangerButton` |
| بطاقات | `StyleCard`, `BuildSummaryCard` |
| تنقل | `StyleTabs`, `StyleHeader` |
| إدخال | `StyleFieldLabel`, `StyleInput` |
| جداول | `StyleGrid`, `StyleStatusColumn` |
| حوارات/حالات | `ShowError`, `ShowInfo`, `ShowWarn`, `ShowConfirm` |
| سلوك | `RunBusy` (قفل الواجهة أثناء العملية), `BindDictionary` |
| تطبيق المظهر | `Apply(form)` = RTL + mirror كامل؛ `Apply(form, mirrored=false)` **لنوافذ MDI** (WS_EX_LAYOUTRTL غير مدعوم لأبناء MDI — القاعدة الموثقة في الكود) |

### 1.5 فجوات نظام التصميم القائم

- Light فقط — لا Dark Theme ولا بنية pallete قابلة للتبديل.
- لا حفظ تفضيلات المظهر.
- لا نظام مسافات/قياسات يتفاعل مع DPI (لا AutoScaleMode في أي شاشة).

## 2. المكوّنات المشتركة غير النافذية (13 Helper/Component)

| المكوّن | الأسطر | الدور |
|---|---|---|
| `Theme` | 456 | نظام التصميم (§1) |
| `MenuIcons` | — | مصانع الأيقونات — **43 حالة `case`** (keys نصية → Glyphs مرسومة برمجيًا، بلا ملفات صور) |
| `ListScreens` | — | مصانع قوائم الجداول الموحدة: صفوف الشاشات القابلة للنسخ، labels العدّ/الفراغ (`CreateCountLabel`/`CreateEmptyLabel` — تستخدمها حتى FrmReports) |
| `BarChartPanel` | 164 | رسم أعمدة برمجي (Dashboard) — يحوي 6 ألوان `FromArgb` خاصة به |
| `DatabaseSetupPanel` | 252 | لوحة إعداد قاعدة البيانات (12 Location / 11 Size ثابتة) |
| `GridPrintHelper` | — | طباعة DataGridView — **أعلى انحراف لوني: 8 `FromArgb`** |
| `EmployeeResolve` | — | بحث/اختيار موظف موحد (يُستخدم في شاشات الإدخال) |
| `UserNames` | — | تحويل معرّفات مستخدمين إلى أسماء للعرض |
| `PrintProfile` / `PrintOptions` | — | ترويسة الطباعة (الشعارات، العناوين، rule 36) |
| `ReasonDialog` | — | حوار سبب الإجراء الموحد |
| `FrmAlertToast` | — | إشعارات منبثقة غير معيقة |
| `FrmPreviewHost` | — | حلقة معاينة DEBUG (`/preview`) — بذرة Preview Studio |
| `FrmModuleHome` | partial | صفحات هبوط الوحدات (6 استخدامات داخل MDI) |

## 3. عدادات الأدوات الكلية (من الماسح — إجمالي 100 ملف)

| النوع | العدد | ملاحظات |
|---|---|---|
| Labels | 336 | — |
| Buttons | 293 | معظمها عبر `Style*Button` |
| DataGridView | 134 | العمود الفقري للعرض |
| TextBox | 102 | — |
| ComboBox | 59 | — |
| DateTimePicker | 46 | — |
| NumericUpDown | 26 | — |
| CheckBox | 23 | — |
| RadioButton | **0** | لا يوجد أيًّا — القرارات عبر Combo/Dialogs |
| GroupBox | 2 | — |
| TabControl | 3 | — |
| ListView | 0 | — |
| Panels | 93 | حاويات |
| MenuStrip/Menu | 64 | عناصر القوائم (53 NavItem + تذييلات) |
| ShowDialog (استدعاءات) | 77 | عبر 35 فاتح حوار موثق |

## 4. الانحرافات عن نظام التصميم (قابلة للحصر — ليست تقديرية)

### 4.1 انحراف الألوان: 39 استخدام `Color.FromArgb` خارج Theme/MenuIcons

| الملف | العدد |
|---|---|
| GridPrintHelper.cs | 8 |
| FrmSplash.cs | 7 |
| BarChartPanel.cs | 6 |
| FrmDashboard.cs | 5 |
| FrmMain.cs | 2 |
| FrmEmployeeSchedule.cs | 2 |
| FrmAlerts.cs | 2 |
| FrmLicense / FrmEmployeeFile / FrmEmployeeEdit / FrmDemoData / FrmBackupRestore | 1 لكل منها |
| (بقية توزيع الإجمالي 39 موثقة في بيانات المسح) | — |

### 4.2 انحراف الخطوط: 2 استخدام `new Font` خارج Theme

### 4.3 قراءة الانحرافات

معظم الانحرافات مبررة وظيفيًا جزئيًا (طباعة بحاجة لألوان ثابتة على الورق، Splash شاشة إطلاق خاصة، BarChartPanel رسوم بيانية) — لكنها **لا تمر عبر Theme**، أي أن أي تغيير هوية بصرية مستقبلي (مثل Dark Theme) لن يشملها تلقائيًا. المعالجة المقترحة في المرحلة 02: نقلها إلى ثوابت Theme مسماة (بدون تغيير القيم البصرية).

## 5. أنماط المكوّنات المتكررة (لإعادة الاستخدام في المرحلة 04)

1. **شاشة قائمة نمطية:** شريط أدوات فلاتر + DataGridView موسط عبر `ListScreens` + label عدّ + أزرار إجراءات — النمط السائد في ~40 شاشة MDI.
2. **حوار إدخال نمطي:** FLP عمودي من `StyleFieldLabel` + `StyleInput` + زر حفظ/إلغاء + `ShowConfirm` — النمط السائد في الحوارات.
3. **بطاقة إحصاء:** `BuildSummaryCard` — موجودة بالفعل وتستخدم في Dashboard وصفحات الهبوط.
4. **عمود حالة ملوّن:** `StyleStatusColumn` + `StatusPillColor`.
5. **اختيار موظف:** `EmployeeResolve` موحّد بدل بناء بحث لكل شاشة.

## 6. ما الذي ينقص المكتبة (فجوة المواصفة في ماستر برومبت §7)

- أزرار: `Icon Button` و`Success Button` غير موجودة كـAPI.
- إدخال: `Search Input` و`Multiline Input` كنمط موحد غير معياريين.
- جداول: `Searchable Grid` و`Editable Grid` كأنماط موحدة غير موجودة (كل شاشة تبني بحثها).
- حوارات: `Warning Dialog`/`Custom Dialog` كبنية مركزية جزئية فقط (`ShowWarn` موجود).
- إشعارات: `FrmAlertToast` موجود لكنه غير معياري كواجهة مكتبة موثقة.
