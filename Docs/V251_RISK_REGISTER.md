# V251_RISK_REGISTER — سجل المخاطر (Phase 00)

التصنيف: **P0** يهدد البيانات/يمنع الاستخدام · **P1** أمني/تشغيلي مؤثر · **P2** جودة/توافق/واجهة · **P3** تحسين غير عاجل.
كل item أدناه مثبت على السورس الفعلي (وليس افتراضيًا).

| # | الدرجة | المخاطر | الدليل | الإصلاح الأقل الممكن | المرحلة |
|---|---|---|---|---|---|
| R-01 | **P1** | `PasswordHasher` يستخدم SHA-256 بملح — دالة هاش سريعة غير مقاومة للاختراق بالاقتحام الخشن (brute-force)، وليست PBKDF2 كما تفترض المهمة | `HR.Helpers/PasswordHasher.cs` | الترحيل إلى PBKDF2 (HMAC-SHA256) مع التحقق من القديم ثم إعادة Hash تلقائيًا عند نجاح الدخول | Phase 03 |
| R-02 | **P1** | البيانات الحيوية (MDB، السجلات، النسخ الاحتياطي) تُكتب بجانب ملف التشغيل (`BaseDirectory`) — عند التثبيت تحت Program Files قد تفشل الكتابة لحساب Standard User؛ تعدد المستخدمين على الجهاز يشارك نفس القاعدة | `HR.Helpers/AppContext.cs` (`DataFolder`/`DatabasePath`/`LogsFolder`)، `HR.BLL/BackupBLL.cs` (`DefaultBackupFolder`) | نقل المسارات الافتراضية إلى مجلد بيانات مشترك(per-machine) مع معالجة رفض الكتابة | Phase 01 |
| R-03 | **P1** | لا بنية اختبارات آلية إطلاقًا — أي إصلاح لاحق لا يملك شبكة أمان؛ الوثائق تصف سيناريوهات لا تُنفَّذ | غياب أي مشروع اختبار/إطار عمل في `.sln` و `.csproj` | قرار معماري: إنشاء `HR.Tests` (يتطلب مبررًا وموافقة حسب قيود المهمة) | Phase 00 Gate |
| R-04 | **P2** | تعارض GUID لمشروع HR.UI بين `.sln` (`{B4A71C2E…}`) و `.csproj` (`{7A1F3C63…}`) — قد يسبب مشاكل تحميل في Visual Studio رغم نجاح MSBuild | `ModernTime.sln` vs `HR.UI/HR.UI.csproj` | توحيد GUID في أحد الملفين (الأقل تغيرًا: تصحيح الـ `.sln`) | Phase 07 |
| R-05 | **P2** | أرقام الإصدار غير موحدة: المشاريع `1.0.0.0`، `HR.UI` بـ `AssemblyVersion 1.1.0.0` و `FileVersion 1.0.0.0`؛ ولا أثر لـ «2.5.0» في الكود أو الوثائق | `*/Properties/AssemblyInfo.cs` | توحيد على `2.5.1.0` في Phase 07 وفق قرار حول projects المشمولة | Phase 07 |
| R-06 | **P2** | الافتراض القاعدي للمهمة («.NET 4.8», «PostgreSQL», «Installer») **مخالف للسورس** (4.0 Client، Access فقط، لا مثبت) — تنفيذ المراحل كما صيغت قد يقود لتغييرات معمارية واسعة ممنوعة | فحص كل `.csproj` + غياب Npgsql/Installer | مراجعة نطاق المراحل قبل التنفيذ (انظر Implementation Plan) | Gate |
| R-07 | **P3** | README يقول 36 جدولًا والفعلي 42؛ ويشير إلى `HR.Reports` غير الموجود (PHASE13 يكرر «المجلد جاهز») | `README.md`, `Docs/PHASE13_STATUS.md`, `Database/ModernTime_Schema.sql` | تصحيح الوثائق في Phase 08 | Phase 08 |
| R-08 | **P3** | `AppContext.LogsFolder` ينشئ المجلد كجانب أثر داخل getter — إنشاء خفي للمجلد عند مجرد قراءة الخاصية | `HR.Helpers/AppContext.cs` | نقل إنشاء المجلد إلى موقع الكتابة الفعلي أو توثيقه | Phase 01 |
| R-09 | **P3** | `FrmPreviewHost` مغلّف بـ `#if DEBUG` — لا يمكن استخدامه للمعاينة في builds الإصدار؛ لا بديل آلي | `HR.UI/UI/FrmPreviewHost.cs`, `HR.UI/Program.cs` | قرار: إبقاء DEBUG-only أو إضافة وآلية معاينة آمنة | Phase 04/05 |
| R-10 | **P2** | CI يبني فقط دون اختبار أو فحص أمني؛ Release يُنشر تلقائيًا عند أي Tag `v*` | `.github/workflows/build.yml` | إضافة خطوة تحقق في Phase 08 (ضمن الإمكانيات المتاحة) | Phase 08 |

## مخاطر متعلقة بالنطاق (ليست عيوب كود)

- **N-01:** Phase 02 (DPAPI) و Phase 04 (FlaUI/VisualTestRunner) و Phase 06-Npgsql و Phase 07-MSI — **مراحل بلا موضوع** في السورس الحالي؛ تنفيذها حرفيًا سيخترق قيد «ممنوع إنشاء مشروعات جديدة دون مبرر».
- **N-02:** ترقية Target Framework من 4.0 إلى 4.8 (إن طُلب) تغيير بيئي شامل يمس كل Projects و CI — يحتاج قرارًا صريحًا وحده.
