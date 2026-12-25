# UI_REDESIGN_ROADMAP — ModernTime UI

> **الحالة:** المراحل 01–08 **مكتملة** (آخر تحديث: 2026-12-25). المتبقي: المرحلة 09 (اختبارات الانحدار) والمرحلة 10 (التوثيق والإصدار).
> **المصدر:** خارطة الطريق الأصلية مبنية على أرقام المسح الفعلي (SCREEN_INVENTORY.md). الأولوية الحاكمة: Architecture Integrity → Functionality → Responsiveness → Visual Quality → Maintainability.
>
> ## ملخص الإنجاز
>
> | المرحلة | الحالة | ملاحظات |
> |---|---|---|
> | 01 — Full Project & UI Audit | ✅ مكتملة | 7 وثائق في Docs/UI |
> | 02 — UI Architecture & Design System | ✅ مكتملة | توحيد Theme tokens |
> | 03 — Responsive Layout Engine | ✅ مكتملة | DPI-aware + MinimumSize |
> | 04 — Reusable UI Components | ✅ مكتملة | Theme API gaps + composite components |
> | 05 — Visual Preview Studio | ✅ مكتملة | DEBUG-only `/preview` |
> | 06 — Visual Testing & Diagnostics | ✅ مكتملة | FlaUI-based `/uitest` runner |
> | 07 — Main Application Redesign | ✅ مكتملة | FrmMain, FrmLogin, FrmSplash, FrmModuleHome |
> | 08 — Redesign All Modules and Screens | ✅ مكتملة | 34 MDI + 13 Dialog + جميع Edit forms — أزرار موحّدة عبر Theme.Style*Button |
> | 09 — Full Regression & Compatibility Testing | ⏳ قادمة | تحتاج Windows + Jet/PostgreSQL |
> | 10 — Final Documentation & Release | ⏳ قادمة | توثيق + وسم v* بأمر صريح |

---

## 1. المراحل العشر (حسب ماستر برومبت §12) مع نطاق كل مرحلة

| المرحلة | النطاق المستند إلى التدقيق | مخرَج القبول الرئيسي |
|---|---|---|
| 01 — Full Project & UI Audit | **منجزة** (7 مستندات في Docs/UI) | تقرير المالك + 3 قرارات معمارية |
| 02 — UI Architecture & Design System | توسيع Theme.cs (456 سطرًا) إلى نظام كامل: palettes (Light/Dark حسب قرار المالك)، طباعة، مسافات، حالات، حفظ تفضيلات؛ نقل الـ39 انحرافًا لونيًا إلى ثوابت مسماة | Design System موثق + ماسح إتساق آلي (باستخدام بيانات /tmp/ui_scan) |
| 03 — Responsive Layout Engine | قواعد التحويل: ثابت → TLP/FLP/Dock/Anchor، AutoScroll حاجز، MinimumSize، سياسة AutoScaleMode + قرار DPI | معايير §7 من RESPONSIVE_READINESS_REPORT |
| 04 — Reusable UI Components | مكتبة المكونات (سد فجوات §6 من UI_COMPONENT_INVENTORY: Icon/Success Button، Search Input، Searchable/Editable Grid، حوارات موحدة) — فوق Theme لا بديلًا عنه | معرض مكوّنات داخل Preview Studio |
| 05 — Visual Preview Studio | تطوير FrmPreviewHost (DEBUG `/preview` الموجود): Screen Preview، Component Gallery، Resolution Selector (1920→1024)، Theme Selector، RTL Preview، Layout Diagnostics، Screenshot، Before/After + بيانات تجريبية آمنة | معاينة شاشات حقيقية بالنفس المكونات المستخدمة في الإنتاج |
| 06 — Visual Testing & Diagnostics | فحص حدود آلي (تداخل/خروج/اقتطاع/RTL/DPI) — داخليًا بلا مكتبات أو FlaUI **بعد موافقة المالك** | تشغيل آلي على كل شاشة عند كل استبانة |
| 07 — Main Application Redesign | FrmMain + FrmLogin + FrmSplash + صفحات الهبوط (FrmModuleHome) | اختبار حي على جهاز المالك |
| 08 — Redesign All Modules and Screens | 52 MDI + 32 Dialog — دفعات حسب الأولوية/الصعوبة أدناه، وحدة واحدة لكل كومِيت | كل شاشة: كود مقروء كاملًا → تخطيط → تنفيذ → اختبار استبانات → لقطات → توثيق |
| 09 — Full Regression & Compatibility Testing | انحدار وظيفي كامل (لا تغيير منطق) + قاعدتا Jet/PostgreSQL | صفر أخطاء وظيفية ناتجة عن إعادة التصميم |
| 10 — Final Documentation & Release | توثيق المكونات وقواعدها + إصدار موسوم (وسم بأمر صريح فقط) | مستندات + Release بوسم v* |

## 2. أولويات الشاشات (P1/P2/P3 من SCREEN_INVENTORY)

**P1 (أول دفعة تصميم بعد البنية التحتية — 11 شاشة):**
`FrmMain`, `FrmDashboard`, `FrmEmployees`, `FrmLeaves`, `FrmLeaveEdit`, `FrmEmployeeEdit`, `FrmMonthlySchedule` (4 partials), `FrmAttendanceCalc`, `FrmScheduleChanges`, `FrmEmployeeFile` (1475 سطرًا — الأكبر), `FrmReports` (884).

**P2:** باقي شاشات الوحدات النمطية (~40 MDI) — الغالبية «قائمة نمطية» عبر ListScreens، تحويل متكرر منخفض المخاطر.

**P3:** الحوارات الصغيرة والـhelpers وSplash.

## 3. ترتيب التنفيذ داخل كل شاشة (قواعد ماستر برومبت §10 حرفيًا)

اقرأ الكود كاملًا → افهم الوظيفة → حدد كل الأدوات والأحداث → سجل التصميم الحالي (لقطات قبل) → حدد المشكلات → ضع التخطيط الجديد قبل التنفيذ → نفّذ بالمكونات الموحدة → اختبر على 5 استبانات (توسيع/تقليص/تغيير أبعاد) → لقطات بعد → اختبر جميع الوظائف → وثّق. **نجاح Build وحده لا يُغلق الشاشة.**

## 4. قواعد الحماية المرافقة لكل مرحلة (من UI_DEPENDENCY_MAP §7)

لا إعادة تسمية أصناف، لا تغيير توقيع Theme.Apply، حفظ عقد ShowForm (type+Tag)، حفظ قاعدة MDI بلا mirror، حفظ آلية الصلاحيات، وفصل أي مساس بالمنطق كطلب تغيير مستقل يُعرض على المالك.

## 5. القرارات المعمارية المعلّقة (لا تنفيذ قبل حسمها)

1. **FlaUI** للاختبار البصري (مكتبة خارجية — تتطلب موافقة صريحة) أم أتمتة داخلية بلا مكتبات.
2. **إعلان DPI awareness** ومستواه (لا شيء / System-aware / Per-Monitor v2) — قرار يغيّر مقاييس البكسل عالميًا.
3. **نطاق Dark Theme** (إدراجه في المرحلة 02 أو تأجيله لما بعد استقرار Light).

## 6. تقدير جهود نسبي (من عمود الصعوبة الموزون — ليس زمنًا مطلقًا)

أعلى 5 ملفات صعوبة: FrmEmployeeFile (1475L، جداول كثيفة)، FrmMain (1087L، مركز تنقل)، FrmReports (884L، 25 تقريرًا)، FrmEmployeeEdit (874L، نماذج طويلة)، FrmLeaves (791L). FrmMonthlySchedule موزع على 3 partials (≈1300 سطرًا إجمالًا) يُعامل وحدة واحدة.
