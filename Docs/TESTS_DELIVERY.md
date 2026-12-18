# توثيق منظومة الاختبارات وخط التسليم — المرحلة الثانية عشرة (بند 12-أ)

> النموذج المعتمد §7 من المخطط المؤسسي: وثيقة مكتوبة من قراءة فعلية للكود المصدري لمنظومة
> الاختبارات وخط CI/التسليم، وليست من أسماء الملفات. المصدر: فرع الكود
> `vibe/moderntime2-phase1-audit-5a98c5` (آخر كومِيت `7cfc11b`) — ملفان بمجموع 4797 سطرًا
> (HR.Tests: 20 ملف .cs بمجموع 4575 سطرًا + HR.Tests.csproj 69 = 4644؛
> .github/workflows/build.yml 153)؛ كل الأرقام والأدلة أدناه من الكود الحرفي.
> لا شاشات UI في هذه المرحلة أصلًا — النطاق طبقة الاختبار وخط التسليم خلف كل الشاشات.
> المثبِّت ModernTimeSetup.iss وُثّق سلفًا في BACKUP_INSTALL.md §3 (المرحلة الحادية عشرة)
> — مرجع متبادل ولا إعادة توثيق.
> لا قرار صلاحيات معلَّق في هذه الوحدة: بوابة الاختبار إلزامية في CI، وخط الإصدار يعمل
> بالوسوم فقط. لا فجوة وظيفية موثقة اكتُشفت أثناء التوثيق.

---

## 1. منظومة الاختبارات QA (HR.Tests)

النطاق: 4644 سطرًا في 21 ملفًا (20 ملف .cs + csproj). بلا إطار اختبارات خارجي —
قرار معماري معلن في الكود نفسه.

| # | العنصر | الوصف كما هو مبني |
|---|---|---|
| 1 | المؤطرة | TestHarness.cs (65 سطرًا) بلا إطار اختبارات خارجي — ملاحظة الملف: «CI has no VS test runner»؛ Check.True(condition, message) وCheck.Equal<T>(expected, actual, message) ترميان TestFailureException عند الإخفاق مع رسالة «expected: X, actual: Y» (TestHarness.cs:10-31) |
| 2 | العدّاد والبوابة | TestRunner.Run(name, test) يعدّ _passed/_failed ويطبع «[PASS]/[FAIL] الاسم :: الرسالة»؛ Finish يطبع «Passed: X, Failed: Y, Total: Z» ويعيد 0 عند صفر إخفاقات وإلا 1 — البوابة هي رمز الخروج لعملية الاختبار كلها (TestHarness.cs:33-65) |
| 3 | المشغّل | HR.Tests/Program.cs (30 سطرًا): Main يدعو RunAll() لسبع عشرة حزمة اختبارية بالترتيب ثم TestRunner.Finish()؛ السطر المفتوح يعلن النطاق: «ModernTime 2.0 QA suite (HR.Tests) - pure logic, no database» (Program.cs:7-27) |
| 4 | التثبيتات المشتركة | EngineFixtures.cs (148 سطرًا): «Shared in-memory fixtures for AttendanceEngine scenarios (no database)» — DefaultRules بقيم معلنة: سماح تأخير 30 دقيقة، سقف 60 للحادثة، رصيد شهري 360 دقيقة، سماح انصراف مبكر 15، نافذة بصمة مكررة 1 دقيقة، عتبة إضافي 30، إضراب 1.5×، عطلة 2.0×، سقف عمل متصل 24 ساعة، راحة الجمعة، RestCrossMidnightHours=4 + ورديات نهارية/ليلية بمواعيد محددة (:14-38+) |
| 5 | الحزم السبع عشرة | AttendanceEngineTests (709)، LeaveEngineTests (446)، LeaveWorkflowTests (432)، DatabaseConfigTests (395)، LicenseStudioTests (378)، ScheduleRulesTests (313)، PostgreSqlSchemaUpgradesTests (222)، DataTransferTests (198)، DatabaseSetupBllTests (198)، LicenseTests (183)، PostgreSqlSqlTranslatorTests (161)، PasswordHasherTests (155)، SecurityGuardTests (147)، DalSignatureTests (140)، ArabicDataTests (100)، LeaveOpsTests (97)، MonthLockTests (58) — تغطي محركَي الحضور والإجازات وقواعد الجداول وقفل الشهر وترجمة SQL وترقيات مخطط PostgreSQL وتهيئة قاعدة البيانات وترميز البيانات العربية وتوقيع كلمات المرور وحراسة الأمن وواجهات DAL وترخيص النظام |
| 6 | مشروع الاختبار | HR.Tests.csproj (69 سطرًا): OutputType=Exe على TargetFrameworkVersion v4.8 بـ Compile Include="**\*.cs" (تجميع glob لا قوائم)؛ مراجع إطار ثلاثة فقط (System/System.Core/System.Data) ومراجع مشروعية للستة: Entities/Helpers/Services/DAL/BLL/LicenseStudio — لا مرجع HR.UI: الاختبار تحت الواجهة بمستوى BLL/Services/DAL (:9-65) |
| 7 | الحالة المرجعية | آخر عدّ موثق في رسائل كومِيتات الوحدات على فرع الكود: «Passed: 155, Failed: 0, Total: 155» — CI أخضر عند رأس الفرع `7cfc11b` (run 50087310207)؛ العدّ ينمو مع كل وحدة تضيف اختبارات |

---

## 2. خط CI والتسليم (.github/workflows/build.yml)

النطاق: ملف واحد 153 سطرًا — خط أنابيب واحد يغطي البناء والاختبار والتغليف والإصدار.

| # | العنصر | الوصف كما هو مبني |
|---|---|---|
| 1 | المشغلات والصلاحيات | push إلى master + وسوم «v*» + كل pull_request؛ permissions: contents: write (لإنشاء الإصدارات) (build.yml:8-17) |
| 2 | بيئة البناء | windows-latest + setup-msbuild؛ ملاحظة الترويسة: «عملاء Windows لا يشملون إلا targeting pack» — تُثبَّت الحزم المرجعية net48 من NuGet (Microsoft.NETFramework.ReferenceAssemblies.net48) وتُمرَّر لـMSBuild عبر FrameworkPathOverride (:1-7/:19-28) |
| 3 | ختم الإصدار | على الوسوم فقط: regex يستبدل AssemblyVersion/AssemblyFileVersion في HR.UI\Properties\AssemblyInfo.cs بقيمة الوسم + «.0»؛ الوسم يجب أن يكون vMAJOR.MINOR.PATCH صرفًا وإلا يُتخطى الختم بلا فشل (:31-44) |
| 4 | البناء | msbuild ModernTime.sln /m Release بمنظومة x86 الكاملة عبر FrameworkPathOverride (:46) |
| 5 | بوابة الاختبار | «Run QA tests (pure logic, no database)»: تشغيل HR.Tests\bin\Release\HR.Tests.exe وفحص $LASTEXITCODE — أي رمز غير صفري يُفشل الخطوة كلها: لا دمج بلا اختبار (:48-51) |
| 6 | تجميع Npgsql | Npgsql 4.1.14 + ست تبعيات مثبَّتة الإصدارات (System.Threading.Channels 4.7.1، System.Memory 4.5.5، System.Runtime.CompilerServices.Unsafe 4.7.1، System.Buffers 4.5.1، System.Numerics.Vectors 4.5.0، System.Text.Encoding.CodePages 4.7.1) — تُجمع وقت التشغيل بلا مرجع تجميعي؛ اختيار TFM متساقط (net461→net46→net451→netstandard2.0) مع تحذير عند غياب التجميع، وخطأ قاسٍ «Npgsql.dll missing from output» إذا لم يصل Npgsql.dll نفسه (:53-83) |
| 7 | جمع المخرجات | Copy-Item HR.UI\bin\Release\* إلى output\ + مخططا Database\ModernTime_Schema.sql وDatabase\PostgreSQL_Schema.sql إلى output\Database\؛ ثم ضغط output\* إلى ModernTime.zip (:85-98) |
| 8 | حماية حزمة العميل | فحص تسرب صريح: ظهور LicenseStudio.exe في output\ = خطأ فادح — «LicenseStudio deliberately ships ONLY as its own LicenseStudio.zip؛ إنها أداة مطوّر ويجب ألا تسافر داخل حزمة العميل» (:90-92) |
| 9 | أداة المطور | LicenseStudio.zip تُجمع من LicenseStudio\bin\Release مع LicenseStudio.exe.config إلزاميًا — غياب .config خطأ فادح «كي يظهر خطأ بدء التشغيل القاتل بدل أن يفشل صامتًا»؛ غياب الأداة نفسها خطأ فادح (الحل كله بُني) (:100-113) |
| 10 | المثبِّت في CI | choco install innosetup ثم ISCC على Installer\ModernTimeSetup.iss؛ غياب ISCC يتخطى تجميع المثبِّت بلا فشل (اختياري)؛ نجاحه يُفحص برمز الخروج ويُبلغ بحجم MGO.HR-Setup.exe (:115-127) |
| 11 | الأصول المنشورة | ثلاثة artifacts: MGO.HR-Setup (إن وُجد)، ModernTime-win-x86 (ModernTime.zip)، LicenseStudio-tool (:129-138)؛ ثم «Create release (tags only)»: gh release create بالوسم بـ --verify-tag --generate-notes وأصول ModernTime.zip + MGO.HR-Setup.exe + LicenseStudio.zip عند توفرها (:140-152) |
| 12 | الحالة المرجعية | الوسوم المنشورة على origin حتى v2.3.11 (git ls-remote) منشورة بإصدارات بهذه الآلية؛ CI أخضر على رأس فرع الكود `7cfc11b` (run 50087310207) |

---

## ملحق الوثيقة — حدود التغطية

- **ما تغطيه هذه الوثيقة**: منظومة الاختبارات (HR.Tests — 4644 سطرًا) وخط CI/التسليم (build.yml — 153 سطرًا) من كومِيت الكود `7cfc11b` حرفيًا — 4797 سطرًا.
- **ما لا تغطيه**: المثبِّت ModernTimeSetup.iss (موثق في BACKUP_INSTALL.md §3 — المرجع المتبادل)؛ شاشات UI (لا شيء في هذه المرحلة)؛ محتوى الحزم السبع عشرة تفصيلًا حادثةً بحادثة (مواضع الأدلة هنا على مستوى الحزمة وملفها وحجمه).
- **ما لم يُختبر (بيئي — G5 معلق عند المالك)**: اختبارات تكامل Jet/Npgsql الحقيقية، قياسات الأداء، الانقطاع أثناء التشغيل، تشغيل المثبِّت على جهاز نظيف، وإنشاء إصدار فعلي من وسم جديد — التوثيق هنا قراءة كود وخط CI ولا ينفذ أيًا من ذلك.
- **لا قرار صلاحيات معلَّق، ولا فجوة وظيفية موثقة** اكتُشفت أثناء التوثيق؛ إن ظهر شيء لاحقًا يُعرض على المالك قبل أي تنفيذ.
