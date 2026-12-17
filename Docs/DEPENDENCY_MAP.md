# DEPENDENCY_MAP.md — خريطة الاعتماديات (بعد المرحلة الأولى DB1a)

> موثّق ضمن المرحلة الأولى (Database Layer Refactoring) من خطة `REFACTORING_ROADMAP.md`.
> كل معلومة هنا مُتحقَّق منها من ملفات csproj الفعلية ومن عبارات `using` في المصدر، على الفرع `vibe/moderntime2-phase1-audit-5a98c5`.

---

## 1. رسم الاعتماديات بين المشاريع (متحقَّق من csproj)

```
HR.Entities ──► (لا يعتمد على أي مشروع)

HR.Helpers ──► HR.Entities

HR.DAL ──► HR.Entities, HR.Helpers  (+ مرجع COM: ADOX لإنشاء ملف Access فقط)

HR.Services ──► HR.Entities, HR.DAL, HR.Helpers        ⚠ انظر الربط N1 أدناه

HR.BLL ──► HR.Entities, HR.DAL, HR.Helpers, HR.Services

HR.UI (ModernTime.exe) ──► HR.Entities, HR.Services, HR.BLL, HR.Helpers
                            (لا يوجد أي مرجع إلى HR.DAL — مُتحقَّق: صفر using HR.DAL في HR.UI)

HR.Tests ──► HR.Entities, HR.Helpers, HR.Services, HR.DAL, HR.BLL, LicenseStudio

LicenseStudio ──► مستقل تمامًا (لا مراجع مشاريع)
```

**القاعدة الذهبية المحفوظة:** UI → BLL فقط. أي حاجة جديدة من الواجهة إلى بيانات DAL تمر عبر غلاف في BLL (كما فُعل في LV13: `LeaveBLL.CountBalances` / `LeaveBLL.PolicyVersions`).

---

## 2. الربط غير الصحيح الوحيد المتبقي (N1)

- `HR.Services → HR.DAL`: محركا `ReportEngine` و`DashboardEngine` يقرآن من DAL باطئية تعمارية (BLL يعتمد على Services فلا مرجع معاكس).
- **الحالة بعد SV3b (`d432c43`):** معالج بإعادة فحص الصلاحية داخل المحرك نفسه — جميع التقارير الـ 24 تفتح بـ `Reports.View` والحساسة تلحقها مفاتيحها القائمة (Users.Manage / Audit.View / مجموعة البصمات). DashboardEngine مفتوح بالتصميم (شاشة الإقلاع للجميع، بيانات إجمالية).

---

## 3. تنظيم HR.DAL الداخلي (بعد DB1a — مجلدات بمسؤولية واحدة)

| المجلد | المحتوى | المسؤولية |
|---|---|---|
| (الجذر) | `Db.cs` + ~30 DAL لكل جدول | الواجهة الثابتة (`Db`) ومستودعات الجداول |
| `Abstractions/` | `IDatabaseProvider.cs` (ويضم `IDatabaseMigrationService`)، `IDatabaseDialect.cs` | العقود |
| `Providers/` | المزوّدان (Access OleDb / PostgreSQL Npgsql)، اللهجتان، `PostgreSqlSqlTranslator`، `DatabaseProviderFactory`، `DatabaseEngine`، `DatabaseConfiguration(+Store)`، `ProtectedConfig`، `ConnectionFailureClassifier` | المزوّدات والتكوين |
| `Schema/` | `DbInitializer.cs` + `.Upgrades.cs` + `.Script.cs`، `DbSchema`، `PostgreSqlSchemaUpgrades`، `SchemaMigration(+Runner)` | إنشاء المخطط والترقيات (بعد تقسيم DB1b) |
| `Common/` | `QueryMonitor` | أدوات مشتركة |
| `LeaveManagement/` | 6 DALs لإجازات (Ledger، EarlyReturn، Permission، PolicyVersion، PartTime، SickCycle) | نطاق الإجازات |

**ملاحظات:**
- كل الأسماء (Namespaces) بقيت `HR.DAL` — النقل تنظيمي فقط، ولا يوجد أي تغيير في الواجهات العامة.
- csproj يستخدم wildcard `**\*.cs` فلا يحتاج تعديلًا عند أي نقل/تقسيم.

---

## 4. تنظيم بقية المشاريع (كما هو قبل المرحلة الثانية)

- `HR.BLL` (بعد BL2a): `Employees/ Attendance/ Leaves/ Schedules/ Fingerprint/ Backup/ Licensing/ Permissions/ Common/` + `LeaveEngine/` و`LeaveManagement/` — الجذر يحمل csproj وProperties/ فقط.
- `HR.Services` (بعد SV3a): `Attendance/ Fingerprint/ Excel/ Reports/ Dashboard/`.
- `HR.UI`: 94 ملفًا. التنظيم هو **المرحلة السادسة**.

---

## 5. قواعد الاعتماد للكود الجديد (إلزامية)

1. لا `using HR.DAL` في HR.UI أبدًا.
2. لا SQL خاص بمزوّد داخل HR.UI أو HR.BLL — يُكتب بلهجة Access ويُترجمه `Db.SetCommandText` مركزيًا.
3. Calculators لا تعتمد على `Db.cs` (متحقَّق: محرك الإجازات صفر مراجع Db/DAL).
4. أي DAL جديد يوضع في مجلد مسؤوليته، ويستخدم `Db.P*` ذات المعاملات.
