# ModernTime UI Framework — Phase 04: Reusable UI Components Library

> **الحالة:** منفَّذة (UI phase 04). **المصدر:** `HR.UI/UI/Components/UiComponents.cs` + توسيع `Theme.cs`.
> **المرجع:** فجوات §6 في `UI_COMPONENT_INVENTORY.md`؛ سياسة التبني: المرحلتان 07/08.

## 1. المبدأ الحاكم

هذه المرحلة **بنية تحتية بحتة — صفر تطبيق على أي شاشة**، أي **صفر تغيير بصري وسلوكي**
في v2.4.2 الحالية. كل مكوّن بُني على رموز Theme فقط (لا قيم ألوان/خطوط حرفية)،
وبنمط C# 5 (delegates لا lambdas ذات جسم تعبيري، لا interpolation).

## 2. توسيع Theme.cs (+46 سطرًا) — إغلاق فجوات §6

| الـAPI الجديد | يغلق فجوة | الشكل |
|---|---|---|
| `Theme.StyleSuccessButton(Button)` | Success Button | أخضر `StatusOk` بنفس هندسة الأزرار الثلاثة القائمة |
| `Theme.StyleIconButton(Button)` | Icon Button | 28×28، سطح ثانوي بحد هادئ — للمحارف المرسومة (MenuIcons) |
| `Theme.StyleSearchInput(TextBox)` | Search Input | مظهر الإدخال القياسي بعرض 160 (نمط FrmEmployees) |
| `Theme.StyleMultilineInput(TextBox)` | Multiline Input | Multiline + تمرير رأسي + AcceptsReturn |

## 3. `HR.UI/UI/Components/UiComponents.cs` — مكوّنات مركّبة

الملف يُلتقط تلقائيًا بالترجمة (csproj يستخدم `<Compile Include="**\*.cs" />`
التضمين التكراري — مثبت بغياب AssemblyInfo.cs المسرود صراحة).

| المكوّن | الوظيفة | حدود الاستخدام الموثقة |
|---|---|---|
| `UiComponents.CreateSearchBox(Action onSearch)` | صندوق بحث موحّد: تنويه عربي «بحث...» + إطلاق مؤجَّل 350ms + Enter فوري؛ المؤقت يُحرَّر مع الصندوق | للشاشات الجديدة في 07/08؛ الشاشات القائمة ببحث من الخادم تبقى كما هي حتى دورها |
| `UiComponents.AttachGridFilter(grid, source)` / `FilterGrid(grid, text)` | فلترة عميلة صفوف DataGridView بالاحتواء (case-insensitive) | للشاشات المحمَّلة محليًا فقط؛ الشاشات ببحث BLL (FrmEmployees نمطًا) تستمر بفلاترها |
| `UiComponents.SetPlaceholder(box, text)` | تنويه EM_SETCUEBANNER | تجميلي: قد لا يظهر أثناء التركيز أو تحت RTL معكوس — غيابه آمن |

**فشل مفتوح (fail-open):** صف العملة المرتبط بالبيانات قد يرفض `Visible=false`
— يبقى ظاهرًا مع تجاهل الاستثناء، لا انهيار أبدًا.

## 4. لماذا لا يُطبَّق الآن؟

نفس منطق المرحلة 03: التطبيق الجماعي = سلوك غير مختبر. كل شاشة تتبنى المكوّنات
في مراحلها (07: الرئيسية، 08: الوحدات P1 أولًا) مع فحص بصري لكل حالة تبني،
ويُوثَّق كل تبني في تقرير مرحلته.

## 5. تتبع فجوات §6 من UI_COMPONENT_INVENTORY

| الفجوة | الحالة |
|---|---|
| Success Button | ✅ `StyleSuccessButton` |
| Icon Button | ✅ `StyleIconButton` |
| Search Input (نمط موحد) | ✅ `StyleSearchInput` + `CreateSearchBox` |
| Multiline Input | ✅ `StyleMultilineInput` |
| Searchable Grid | ✅ `AttachGridFilter`/`FilterGrid` (عميل فقط — البحث الخادمي مسار منفصل موثق) |
| Editable Grid | ⏳ مؤجل: كل جداول النظام read-only عبر `StyleGrid`؛ نمط التحرير يُصمم عند أول شاشة تحرير شبكية في 08 |
| Warning/Custom Dialogs | ✅ جزئيًا قائم (`ShowWarn`)؛ الحوارات المركّبة عبر `ReasonDialog` القائمة — لا ازدواج |
| Toast موحد | ⏳ `FrmAlertToast` قائم ويعمل؛ توحيده كواجهة مكتبة موثقة يُفعَّل في 07 |

## 6. المخاطر المتبقية

1. المكوّنات **غير مستخدمة بعد** — أول استخدام فعلي في 07/08 هو الاختبار الحقيقي؛
   ما لم يُختبر هنا: سلوك الـdebounce تحت ضغط إدخال سريع، وفلترة شبكة مرتبطة
   بمصدر بيانات (الصف الحالي).
2. EM_SETCUEBANNER يعتمد على user32 مباشرة (P/Invoke واحد معزول داخل UiComponents)
   — إن ظهرت حساسية RTL في التحقق الحي يُحذف الاستدعاء دون مساس بالبقية.
3. لا تغيير في أي شاشة قائمة: **الفروق في هذا الكومِيت كلها إضافات** (Theme + ملف
   جديد + وثيقة).
