# V251_BASELINE_REPORT — Phase 00 Baseline & Project Verification

- **التاريخ:** 2025-12-25
- **المستودع:** `M7md-Go/MGO.HR` — الفرع `master`
- **نقطة المرجع (Baseline):** Commit `580a80b` — «Fix CS0122: CreateDialog constructor internal»
- **حالة Git:** Working tree نظيف، لا تعديلات غير محفوظة، لا Tags في المستودع
- **طبيعة هذه Phase:** فحص فقط — لم يتم تعديل أي كود مصدري

---

## 1. حالة المشروع قبل التعديل (حقائق مثبتة من السورس الفعلي)

| البند | القيمة الفعلية | ملاحظة |
|---|---|---|
| ملف الحل | `ModernTime.sln` (صيغة Visual Studio 2012) | 6 مشاريع فقط |
| المشاريع | HR.Entities, HR.Helpers, HR.DAL, HR.BLL, HR.Services, HR.UI | **لا يوجد HR.Tests** في الحل |
| إطار العمل المستهدف | **.NET Framework v4.0 Client Profile** (كل المشاريع) | ≠ ما ورد في المهمة (4.8) |
| لغة C# | C# 5.0 (موثّق في README والقيود) | لا ميزات C#6+ |
| قاعدة البيانات | **Microsoft Access (Jet OLEDB 4.0) فقط** | **لا يوجد أي دعم PostgreSQL/Npgsql في الكود** |
| ملف المخطط | `Database/ModernTime_Schema.sql` — لهجة Access DDL (`AUTOINCREMENT`, `YESNO`, `LONG`, `LONGCHAR`) | 42 جدولًا (`CREATE TABLE`) |
| إصدار التجميع | كل المشاريع `1.0.0.0` إلا `HR.UI`: `AssemblyVersion 1.1.0.0` / `FileVersion 1.0.0.0` | **لا يوجد «2.5.0» في الكود أو الوثائق** |
| واجهة المستخدم | WinForms، x86، AssemblyName = `ModernTime` | 63 نموذج `Frm*.cs` (بدون Designer) |
| المثبت (Installer) | **غير موجود** — لا مجلد `Installer` ولا `ModernTimeSetup.iss` | بنود Phase 01/07 المرتبطة بالمثبت متوقفة |
| اختبارات آلية | **لا يوجد** مشروع اختبار ولا مرجع NUnit/xUnit/MSTest | CI يبني فقط، لا يشغّل اختبارات |
| المعاينة البصرية | `HR.UI/UI/FrmPreviewHost.cs` داخل `#if DEBUG` فقط | **لا FlaUI ولا VisualTestRunner.cs** |
| DPAPI / تشفير اتصال | **غير مستخدم** — لا `ProtectedData` ولا `DataProtectionScope` ولا `DatabaseSetup.xml` | Phase 02 كما صيغت غير مطابقة |
| ProgramData | **غير مستخدم** — البيانات بجانب ملف التشغيل | see R-02 |

## 2. المطابقة بين افتراضات المراحل والسورس الفعلي

| بند المرحلة | الحالة |
|---|---|
| Phase 01 — ProgramData وصلاحياته | **معدّل**: لا ProgramData؛ المشكلة الفعلية أن البيانات (MDB/SQL/Logs/Backups) تُكتب بجانب الـ exe داخل مجلد التثبيت |
| Phase 02 — DPAPI + DatabaseSetup.xml | **غير موجود في السورس** — لا شيء لمراجعته |
| Phase 03 — PasswordHasher/PBKDF2 | **قائمة وصحيحة لكن الافتراض خاطئ**: المستخدم حاليًا **SHA-256 بملح** وليس PBKDF2 (انظر R-01) |
| Phase 04 — VisualTestRunner + FlaUI + HR.Tests | **غير موجود** — لا ملفات ولا مشروع |
| Phase 05 — جرد الشاشات | **قابل للتنفيذ**: 63 نموذجًا فعليًا يمكن جردها |
| Phase 06 — Access + PostgreSQL | **النصف الأول فقط**: Access موجود فعليًا؛ **PostgreSQL غير مدعوم إطلاقًا** |
| Phase 07 — Installer/ModernTimeSetup.iss | **غير موجود** — توحيد الإصدار ممكن، فحص المثبت غير ممكن |
| Phase 08 — CI/التوثيق | **قابل للتنفيذ**: workflow واحد (`build.yml`) بدون خطوة اختبار |

## 3. المشكلات المثبتة (Verified) حتى تاريخ Baseline

| # | المشكلة | الدليل |
|---|---|---|
| P-01 | `PasswordHasher` يستخدم SHA-256 سريعة بهاش ملحّ (وليس PBKDF2) — غير مناسبة لكلمات المرور | `HR.Helpers/PasswordHasher.cs` |
| P-02 | بيانات التطبيق (قاعدة MDB، السجلات، النسخ الاحتياطي) تُحفظ بجانب ملف التشغيل (`AppDomain.BaseDirectory`) — أي داخل Program Files عند التثبيت | `HR.Helpers/AppContext.cs` (`DataFolder`, `DatabasePath`, `LogsFolder`) + `HR.BLL/BackupBLL.cs` |
| P-03 | لا بنية اختبارات آلية إطلاقًا؛ التوثيق يصف 15 سيناريو اختبار كنصوص فقط | `Docs/TEST_SCENARIOS.md`، غياب أي مشروع اختبار |
| P-04 | تعارض GUID لمشروع HR.UI بين ملف الحل وملف المشروع | `.sln`: `{B4A71C2E…}` vs `.csproj`: `{7A1F3C63…}` |
| P-05 | أرقام الإصدار غير موحدة ومخالفة للادعاء «2.5.0» | `AssemblyInfo.cs` في كل المشاريع |
| P-06 | README يقول 36 جدولًا بينما المخطط الفعلي 42 جدولًا؛ ويذكر مشروع `HR.Reports` غير الموجود | `README.md` vs `Database/ModernTime_Schema.sql` |

## 4. الاختبارات

- **المتاحة للتنفيذ آليًا:** لا شيء — لا مشروع اختبارات، و CI لا يشغّل أي اختبار (بناء فقط).
- **الموثّقة وغير القابلة للتنفيذ آليًا:** 15 سيناريو قاعدة عمل في `Docs/TEST_SCENARIOS.md` (خاصة بمحرك الحضور `HR.Services/AttendanceEngine.cs` و`HR.BLL/ScheduleBLL.cs`).
- **غير قابلة للتنفيذ في هذه البيئة:** كل اختبارات WinForms التفاعلية، محرك Access Jet (OLEDB خاص بـ Windows)، أي اختبار تثبيت. سيتم توثيقها صراحةً عند الوصول لها.

## 5. الملفات المتوقع تأثرها بكل إصلاح (أولي — يُحدَّث في خطط المراحل)

| الإصلاح المحتمل | الملفات |
|---|---|
| ترقية Hash كلمات المرور + ترحيل تدريجي | `HR.Helpers/PasswordHasher.cs`، `HR.BLL/UserBLL.cs`، `HR.UI/UI/FrmChangePassword.cs` |
| نقل بيانات التطبيق إلى مجلد مشترك آمن | `HR.Helpers/AppContext.cs`، `HR.BLL/BackupBLL.cs`، `HR.DAL/DbInitializer.cs` |
| توحيد رقم الإصدار 2.5.1 | `HR.UI/Properties/AssemblyInfo.cs` (+ بقية المشاريع إن طُلب)، `HR.UI/UI/FrmAbout.cs` |
| إصلاح تعارض GUID | `ModernTime.sln` أو `HR.UI/HR.UI.csproj` |
| جرد/فحص الشاشات | `HR.UI/UI/*.cs` (63 نموذجًا) |

## 6. قرار Gate

هذه Phase لا تتطلب approvals للكود (لا تعديلات). **التقدّم إلى Phase 01 مشروط بمراجعة الفروق الجوهرية في القسم 2** — خصوصًا غياب PostgreSQL والمثبت وبنية الاختبار من السورس الفعلي.
