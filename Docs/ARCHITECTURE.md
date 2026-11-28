# المعمارية — ModernTime 2.0 Enterprise

> توثيق المعمارية الفعلية كما هي في الكود (مُتحقَّق منه بالقراءة، ليس مخططًا مرسومًا بالتمني).

## 1. المشاريع والاعتماديات

| المشروع | المسؤولية | يعتمد على |
|---|---|---|
| `HR.UI` | نماذج WinForms، عناصر العرض، ربط الأحداث | BLL, Entities, Helpers |
| `HR.BLL` | خدمات الأعمال، التحقق، الصلاحيات، سير التطبيق | DAL, Entities, Services, Helpers |
| `HR.DAL` | الوصول لقاعدة Access (Jet OLEDB 4.0)، أوامر SQL، الترانزاكشنات، ترقية المخطط | Entities |
| `HR.Entities` | كيانات المجال، DTO، نماذج المحرك | — |
| `HR.Services` | محرك الحضور `AttendanceEngine` (حاسبة صرفة بلا DB)، أدوات مشتركة | Entities, Helpers |
| `HR.Helpers` | أدوات مشتركة، Logger، PasswordHasher، Theme (في UI)، TextNormalizer | Entities (أدنى حد) |

قاعدة الحلقة: **UI → BLL → DAL/Services**، ولا يصل UI إلى DAL مباشرة، ولا يوجد اعتماد دائري
(تحقَّق من ملفات csproj للمراجع المعلنة، ومن عبارات `using` للمراجع الفعلية).

## 2. القواعد المعمارية المطبَّقة

1. **لا SQL داخل النماذج:** كل الوصول للبيانات عبر `HR.DAL` (بصمة `Db.P`/`Db.PDate`/`Db.PNullableId` للمعاملات المُعلَّمة — يمنع SQL Injection).
2. **فحص الصلاحيات في BLL:** نقاط الدخول الحساسة تبدأ بـ `AppContext.RequirePermission`/`RequireAnyPermission` — الإخفاء في الواجهة ليس حماية. الأمثلة: `FingerprintBLL`، `FingerprintImportBLL.Preview/Commit`، `UserBLL`.
3. **محرك الحضور صرف:** `AttendanceEngine` حاسبة بلا اتصال DB؛ مدخلاته (Blogs/Cells/Leaves/Missions/Holidays/Punches) تُحمَّل دفعة واحدة في `AttendanceBLL`، وكتائجه تُكتب بترانزاكشن مع `SkipKeys` لحماية الأيام اليدوية.
4. **نماذج مبنية بالكود:** النماذج الجديدة (`FrmFingerprintImport`) تُبنى بالكود عبر مساعدات `Theme` بلا ملفات Designer، توحيدًا للمظهر وتجنبًا لكسر Visual Studio.
5. **مركزية الإعدادات:** `SettingsBLL` كاش مع `Refresh()` عند بدء التشغيل؛ أي قيمة جديدة تُزرع idempotently في `DbInitializer` وفي `Database/ModernTime_Schema.sql` معًا.
6. **الأخطاء:** `BusinessException` للأخطاء المتوقعة (رسائل عربية للمستخدم)، و`Logger.LogError` لغير المتوقعة. لا يوجد catch فارغ.

## 3. تدفق البيانات — مثال: إعادة احتساب الحضور

```
FrmAttendanceCalc (UI)
  → AttendanceBLL.Recalculate (BLL: صلاحيات + تحميل دفعة واحد + دمج النتائج)
      → AttendanceEngine.Calculate (Services: حاسبة صرفة، مفاتيح EmployeeId+FullDate/Ticks)
          ← PunchDAL/CellDAL/LeaveDAL/... (DAL: قراءة فقط)
      ← نتائج لكل يوم مع استثناءات
  → كتابة idempotent بترانزاكشن (SkipKeys يحمي التعديل اليدوي، تقرير الأيام المحفوظة)
```

## 4. النقاط الحرجة

- **مفاتيح الأيام:** EmployeeId + التاريخ الكامل (`DateTime.Ticks`) بعد إصلاح A-01 — لا `DayNumber` مجرد.
- **تفرد البصمات:** `UQ_Log (EmployeeId, LogTime, InOutFlag)` هو أساس منع التكرار في التحميل والاستيراد معًا.
- **ترقية المخطط:** `DbInitializer.ApplySchemaUpgrades` (EnsureColumn/EnsureIndex + بذور idempotent) هو المسار الوحيد لتغييرات مخطط قواعد المستخدمين — انظر `MIGRATION_GUIDE.md`.
- **كلمات المرور:** `PasswordHasher` بإصدارات (`PBKDF2$...`) مع ترقية تدريجية — انظر `SECURITY_REVIEW.md` §3.
