# ModernTime UI Framework — Phase 06: Visual Testing & Diagnostics

> **الحالة:** منفَّذة (UI phase 06). **الأدوات:** `/uitest` (عدّاء آلي) + استوديو `/preview` (فحص يدوي).
> **المكتبة:** FlaUI 4.0.0 — **معتمدة من المالك (2026-12-19)**.

## 1. القرار المعماري الحاكم: FlaUI مرجع Debug حصريًا

- الثنائيات مورَّدة في `HR.UI/Libs/FlaUI/` (من nuget.org — الإصدارات أدناه) مع ملفات
  التراخيص (MIT).
- مراجعها في `HR.UI.csproj` داخل `<ItemGroup Condition="'$(Configuration)'=='Debug'">`
  → **Release وCI لا يحلّانها ولا يشحنانها إطلاقًا**، ولا حاجة لتعديل `build.yml`
  ولا NuGet restore.
- `System.Management` مرجع إطار عمل قياسي (موجود في تجميعات .NET Framework 4.8) —
  ليست حزمة NuGet هنا رغم ورودها في nuspec (خاص بمسارات netcore).

| التجميع | الإصدار | المصدر الدقيق |
|---|---|---|
| FlaUI.Core.dll | 4.0.0 | api.nuget.org/v3-flatcontainer/flaui.core/4.0.0 (lib/net48) |
| FlaUI.UIA3.dll | 4.0.0 | api.nuget.org/v3-flatcontainer/flaui.uia3/4.0.0 (lib/net48) |
| Interop.UIAutomationClient.dll | 10.19041.0 | api.nuget.org/v3-flatcontainer/interop.uiautomationclient/10.19041.0 (lib/net45) |

## 2. العدّاء الآلي: `/uitest`

تشغيل نسخة Debug بالوسيط `/uitest` (بوابة `Program.RunVisualTests` داخل `#if DEBUG`):
لكل شاشة من قائمة الاستوديو نفسها (26 شاشة — مصدر واحد مشترك `FrmPreviewHost.ScreenList()`
ومصنع واحد `FrmPreviewHost.CreateForm`):

1. فتح النافذة وضخ الرسائل 600ms للاستقرار البصري.
2. **فحص GDI محافظ** (نفس قواعد تشخيص الاستوديو): أدوات مرئية خارج حدود حاويتها +
   أدوات بحجم صفري. كشف التداخل مستبعد عمدًا (إنذارات كاذبة Dock/RTL).
3. **فحص FlaUI (UIA3)** بأفضل جهد ومقيّد بـ15 ثانية:
   - عناصر UIA خارج حدود النافذة (offscreen).
   - أزرار باسم فارغ (Name).
   - سقف 2000 عنصر/شاشة؛ أي عنصر يرفض قراءة خصائصه يُتجاهل.
4. لقطة PNG لكل شاشة → `bin/Debug/VisualTests/screen_<id>.png`.
5. تقرير شامل → `bin/Debug/VisualTests/uitest_report.md`.

## 3. حواجز الأمان المعمارية

1. **لا قفل واجهة:** استدعاءات UIA COM من خيط UI لنفس العملية قد تت deadlock على
   مضخة الرسائل — الفحص يجري على خيط MTA خلفي بمهلة قصوى 15 ثانية، وخيط UI يواصل
   الضخ؛ تجاوز المهلة يسجل ملاحظة ويستكمل بالفحص المحافظ فقط.
2. **فشل مفتوح:** أي استثناء FlaUI (بيتا سلوك UIA، جلسة بدون UI Automation service)
   لا يوقف العدّاء — يُسجَّل ويُكمل.
3. **كل الكود داخل `#if DEBUG`:** `VisualTestRunner.cs` كاملًا، وبتّا `Program.cs`
   المشروطة، ومراجع csproj مشروطة — **صفر أثر في الإنتاج**.

## 4. تتبع متطلبات §9 من الماستر برومبت

| المتطلب | الحالة |
|---|---|
| UI Automation | ✅ FlaUI UIA3 (خيط MTA + مهلة) |
| Screenshot Capture | ✅ لكل شاشة آليًا + يدويًا من الاستوديو |
| Control Bounds Validation | ✅ GDI (خارج الحاوية/صفر) + UIA (خارج النافذة) |
| Text Visibility Checks | ◐ عبر فحص الأزرار بلا اسم UIA؛ قص النص يبقى مراجعة بصرية للقطات |
| RTL Checks | ✅ مبدّل RTL في الاستوديو؛ العدّاء يفحص الاتجاه الافتراضي (المعكوس) |
| DPI Checks | ◐ عبر فحص الأحجام عند 96؛ القياس الحي 125%+ بند G5 للمالك |
| Screenshot Comparison | ⏳ مؤجل: بلا صور مرجعية بعد — يُفعَّل في 07/08 بعد التقاط «قبل» |
| Layout Diagnostics | ✅ بالعدّاء وبالاستوديو |

## 5. ما لم يُختبر هنا (G5)

- **ترجمة Debug نفسها** لا يغطيها CI (يبني Release فقط) — تشغيل `/uitest` و`/preview`
  عندك هو التحقق الحقيقي؛ إن ظهر خطأ ترجمة في كتلة DEBUG يُرفع فورًا كإصلاح منفصل.
- سلوك UIA الفعلي (التقاط الشجرة، الأسماء) جهاز-معتمد — التقرير الأول عندك هو
  خط الأساس.
