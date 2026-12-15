# MGO.HR v2.3.10 — ModernTime 2.0 / Enterprise Audit — إكمال تحديثات سلسلة v2.3.9

وسم الإصدار: `v2.3.10` (على نفس كومِيت الإنجاز `8eb2d25` — فرع الكود `vibe/moderntime2-phase1-audit-5a98c5` — CI ✅ build + 154 اختبار QA). امتداد مباشر لآخر إصدار منشور `v2.3.9`؛ رقم التطبيق يُختم تلقائيًا من اسم الوسم بخطوة CI «Stamp version from tag» (vX.Y.Z → X.Y.Z.0 في HR.UI/Properties/AssemblyInfo.cs). الوسم المرافق للتدقيق: `audit-phase4-complete` (نفس الكومِيت).

> هذه الملاحظات جاهزة للّصق في GitHub Release يدويًا: Releases → Draft a new release → Choose a tag: `v2.3.10` (existing tag).

## التدقيق والمخططات (فرع الوثائق `vibe/enterprise-audit-367d94`)
- `ENTERPRISE_FEATURE_INVENTORY.md` — جرد كامل لإمكانيات النظام بأدلة من الكود.
- `FEATURE_UTILIZATION_AND_GAPS.md` — الاستغلال والفجوات مع قرارات المالك.
- وثائق Blueprint الست: `ENTERPRISE_INFORMATION_ARCHITECTURE.md` · `FORM_REDESIGN_MATRIX.md` · `WORKFLOW_MAP.md` · `ROLE_EXPERIENCE_MATRIX.md` · `ENTERPRISE_UI_DESIGN_SYSTEM.md` · `UI_IMPLEMENTATION_ROADMAP.md`.

## الوحدات المنفَّذة (كلها CI أخضر — C#5 حرفي، بلا تعديل csproj، بلا تغيير مخطط قاعدة البيانات)
| الوحدة | الكومِيت | الوصف |
|---|---|---|
| U1 | `9a8a935` | توسيع مركز التنبيهات إلى 8 مسارات اعتماد محروسة (AlertsBLL Collectors) |
| M2 | `cc2a566` | تبويبات FrmSettings مجمّعة حسب الوحدة |
| M3 | `9af1da1` | الأرصددة NavItem مستقل؛ FrmLeaves قرارات فقط |
| G1 | `d515935` | toast داخلي لا يطفأ عند زيادة عدد التنبيهات |
| G3 | `8b3cf6f` + G3b/G3c | تفعيل الدورة المرضية (تسجيل الشرائح عند الترحيل) + العكس عند الإلغاء + العارض |
| ENT4b | `b5438d2` | زر ملف الموظف — تحقق/إصلاح |
| ENT2 / ENT3 | `4aba117` / `60e8daa` | ترقيم القوائم + أقفال الشهور + IA-1 |
| P3a | `974a1d7` | تصنيف مركز التقارير حسب 7 وحدات (24 تقريرًا — عرض فقط) |
| P3b | `8e5402f` | تصدير CSV انتقل إلى مركز التقارير (CsvWriter، UTF-8 BOM) |
| P3c | `732d7be` | ست صفحات هبوط للوحدات (FrmModuleHome) تمشي على نفس شجرة القوائم المحروسة |
| P4a | `81e6d25` | شريط «تنبيهات بحاجة إلى إجراء» في لوحة القيادة (AlertsBLL.Summary، تظليل FrmAlerts، حالة فارغة، OpenModule، Polling 120s) |
| P4b | ضمن `81e6d25` + توثيق `8eb2d25` | التأكيد المزدوج على بيانات demo (تسلّل تجهيز موثَّق بشفافية) |

## القرارات المحسومة
- M1 مؤجَّلة (أداة التغطية تبقى في الشاشة) · G4 إبقاء كامل · U3 حُسِم (نصف CSV منفَّذ ونصف التغطية بقرار المالك) · G2 منتهية تلقائيًا · H1–H4 مقصودة.

## المتبقي (اختيار المالك)
- تقرير «تغطية الورديات» في مركز التقارير (إضافة لا نقل) — غير منفَّذ، بانتظار الموافقة.
- اختبارات G5 اليدوية على جهاز حقيقي: التخطيط البصري للشاشات الجديدة، التحديث الحي عند ورود تنبيه، حوارا demo، فتح CSV عربي في Excel.
