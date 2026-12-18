# MASTER_TECHNICAL_AUDIT.md — وثيقة جسر (MGO.HR 2.3.11 → Enterprise)

> **طبيعة الوثيقة**: جسر بين أسماء ملفات المرحلة صفر في البرومبت المؤسسي الجديد (2.3.11 → Enterprise)
> والوثائق الفعلية القائمة في `Docs/` — المضمون موجود بالأدلة؛ هذه الوثيقة تربط الأسماء وتثبّت المرجع الصحيح.
> **تاريخ التثبيت**: 2026-12-15 · **النسخة المرجعية**: v2.3.11 (وسم على `bee3bfa` — هوتفكس SlotPosition، CI أخضر)
> **قاعدة**: لا ادعاء بلا دليل؛ ما لم يُختبر موثّق صادقًا.

---

## 1. خريطة المرجعية (اسم البرومبت ← الوثيقة الفعلية)

| ملف البرومبت | المرجع الفعلي | التغطية |
|---|---|---|
| MASTER_TECHNICAL_AUDIT.md | `Docs/TECHNICAL_AUDIT.md` (141 سطرًا) + هذه الوثيقة | فحص المشروعات الثمانية، خريطة المكونات مقاسة (ملفات/أسطر)، الإعدادات الفعلية من csproj |
| MASTER_FEATURE_MATRIX.md | `Docs/MASTER_FEATURE_MATRIX.md` | جرد الإمكانيات وتصنيفها |
| DEPENDENCY_MAP.md | `Docs/DEPENDENCY_MAP.md` (70 سطرًا) | رسم الاعتماديات بين المشروعات مُتحقق منه من csproj وusing — قيد HR.Services ↛ HR.BLL موثّق |
| DATABASE_COMPATIBILITY.md | `Docs/DATABASE_COMPATIBILITY.md` (62 سطرًا) | قاعدة «اكتب بلغة Access» + جدول الترجمة المطبَّق من `PostgreSqlSqlTranslator` |
| BASELINE_BUILD_REPORT.md | `Docs/BASELINE_BUILD_REPORT.md` | خط أساس البناء والاختبارات المحدّث |
| MASTER_DEVELOPMENT_ROADMAP.md | `Docs/MASTER_DEVELOPMENT_ROADMAP.md` | خريطة المراحل الاثنتي عشرة وحالتها |

## 2. خلاصة الفحص الفني (بالأدلة المقاسة)

- **المشروعات الثمانية** قائمة بأسمائها: HR.Entities، HR.Helpers، HR.DAL، HR.BLL، HR.Services، HR.UI، HR.Tests، LicenseStudio — لا مشاريع جديدة (قيود البرومبت §2.2 محفوظة).
- **فصل الطبقات مُتحقق منه آليًا**: صفر SQL في HR.UI (فحص TECHNICAL_AUDIT §1.1)، والوصول للبيانات من UI عبر BLL فقط.
- **محرك الحضور**: `AttendanceEngine` في HR.Services — محرك حسابي نقي بلا اتصال DB (متطلب §9 محفوظ).
- **محركا Access/PostgreSQL**: لهجان `AccessDialect`/`PostgreSqlDialect` + مترجم SQL مركزي واحد + ترقيات مخطط إضافية idempotent — بما فيها هوتفكس `SlotPosition` (الكلمة المحجوزة `Position` رُفضت من Jet وPostgreSQL معًا، تقرير MOHAMED).
- **الأمان**: PBKDF2 في `PasswordHasher` + ProtectedConfig (DPAPI) — مراجعتها التفصيلية في `Docs/SECURITY_REVIEW.md`.

## 3. المخاطر المثبّتة (تُحدَّث عند تغيّرها)

| المخاطرة | الحالة | المرجع |
|---|---|---|
| لا اختبارات تكامل Jet/Npgsql حقيقية (بيئة التطوير/CI بلا Windows/Jet) | مفتوحة — تتطلب جهازًا فعليًا | `TEST_REPORT.md` §1، `BASELINE_REPORT.md` §1 |
| لا قياسات أداء فعلية (100/500/1000/2000 موظف) | مفتوحة — خطة قياس معلنة دون أرقام مدّعاة | `PERFORMANCE_REPORT.md` (إفصاح إلزامي في ترويسته) |
| 3 تحذيرات CS0108 قائمة (إخفاء أعضاء موروثة، قديمة لا جديدة) | مفتوحة، غير عائقة | `BASELINE_REPORT.md` §1 |

## 4. ما لم يُفحص في هذه البيئة (صادقًا)

تشغيل WinForms فعليًا، محرك Jet، ZKTeco SDK، RTL الفعلي على الشاشات، النسخ الاحتياطي/الاستعادة على قاعدة حيّة — كلها تتطلب جهاز Windows فعليًا وتُختبر تشغيليًا عند المالك (آلية QA اليدوية الموثقة في `TEST_SCENARIOS.md`).
