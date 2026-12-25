# PHASE 09 — خطة اختبارات الانحدار والتوافق

> **الغرض:** قائمة فحص شاملة للاختبار اليدوي على جهاز Windows فعلي بعد اكتمال إعادة تصميم الواجهة (Phase 08).
> **الشرط:** جميع تغييرات Phase 08 كانت **تجميلية فقط** — لا تغيير في المنطق أو قواعد العمل أو الصلاحيات.
> **البيئات المستهدفة:** Windows 7/8/10/11 × Access (Jet 4.0) × PostgreSQL × x86.

---

## 1. اختبارات البناء والتشغيل (CI + محلي)

| # | الاختبار | Expected | كيف |
|---|---|---|---|
| B1 | بناء الحل كاملة (Release/x86) | نجاح بدون أخطاء | CI / MSBuild محلي |
| B2 | تشغيل HR.Tests | 153/153 ناجح | CI خطوة إلزامية |
| B3 | أول تشغيل على قاعدة جديدة | إنشاء MDB من Schema + Admin افتراضي | Windows + Jet |
| B4 | تسجيل الدخول | نجاح + تسجيل في LoginHistory | Windows |

---

## 2. اختبارات الواجهة بعد إعادة التصميم (Phase 08)

جميع الشاشات تم تنسيق أزرارها عبر `Theme.Style*Button`. للتحقق:

### 2.1 الشاشات الرئيسية (P1)

| الشاشة | ما يجب التحقق منه |
|---|---|
| FrmMain | شريط الحالة، التبويبات، القوائم الثمانية، Ctrl+D1..8، F5/F6/F7 |
| FrmDashboard | بطاقات KPI، الشبكات الثلاث، التحديث التلقائي |
| FrmEmployees | الفلاتر، الأزرار (إضافة/تعديل/حذف)، صورة الموظف |
| FrmLeaves | دورة الحياة (pending→approved/rejected)، الأرصدة |
| FrmLeaveEdit | حوار الطلب، قراءة الرصيد الحيّة |
| FrmEmployeeEdit | الحقول،Lookup، الحفظ |
| FrmMonthlySchedule | الشبكة الشهرية، التعبئة التلقائية، القفل/الفتح |
| FrmAttendanceCalc | إعادة الاحتساب، عرض النتائج |
| FrmScheduleChanges | طلبات تعديل الورديات |
| FrmEmployeeFile | الأقسام الأحد عشر، المرفقات |
| FrmReports | 25 تقريرًا + تصدير Excel |

### 2.2 شاشات القوائم النمطية (P2)

لكل شاشة: التحقق من أن الأزرار appears بشكل موحّد (Secondary/Primary/Success/Danger)
وأن الصلاحيات تُعطّل الأزرار المناسبة.

- FrmAdjustments, FrmAlerts, FrmApprovals, FrmArchive, FrmAttendanceExceptions
- FrmAuditLog, FrmBackupRestore, FrmBalanceEntry, FrmCarryForward
- FrmDataCleanup, FrmDbInfo, FrmDbTables, FrmDemoData
- FrmDeviceUsers, FrmEmployeeHistory, FrmEmployeeSchedule
- FrmFingerprintLogs, FrmFiscalYears, FrmLeaveBalances
- FrmLeavePermissions, FrmLicense, FrmLoginHistory, FrmLongLeaveTypes
- FrmMissions, FrmMonthLocks, FrmOvertime, FrmPartTime, FrmPenalties
- FrmPublicHolidays, FrmRoles, FrmRotationTemplates, FrmSettings
- FrmShifts, FrmSickCycles, FrmUsers, FrmPermissions
- FrmDevices, FrmLookupManager, FrmLongLeaves, FrmLeavePolicies
- FrmPrintSettings, FrmFingerprintImport

### 2.3 الحوارات (Dialogs)

| الحوار | ما يجب التحقق منه |
|---|---|
| FrmAbout | زر الإغلاق + رابط المشروع |
| FrmChangePassword | الحفظ + تغيير كلمة المرور |
| FrmDataTransfer | التصدير/الاستيراد بين Access و PostgreSQL |
| FrmDatabaseSettings | اختبار الاتصال + الحفظ |
| FrmRejectReason | إدخال سبب الرفض |
| FrmManualPunch | الإدخال اليدوي للبصمات |
| FrmEarlyReturn | العودة المبكرة |
| FrmEmployeeFiles | إضافة/فتح/حذف المرفقات |
| FrmLeaveLedger | دفتر حركات الأرصدة + الطباعة |
| FrmDbStructure / FrmDbTableData | استعراض هيكل/بيانات الجداول |

---

## 3. اختبارات التوافق مع قواعد البيانات

| # | الاختبار | Access (Jet) | PostgreSQL |
|---|---|---|---|
| DB1 | اتصال + استعلامات أساسية | ✅ | ✅ |
| DB2 | معاملات (Transaction/Rollback) | ⏳ يحتاج Windows | ⏳ يحتاج PostgreSQL |
| DB3 | البيانات العربية (UTF-8) | ⏳ | ⏳ |
| DB4 | الترقية التزايدية (SchemaUpgrades) | ⏳ | ⏳ |
| DB5 | الفهارس الساخنة (22 فهرس) | ⏳ | ⏳ |

> **ملاحظة صدق:** اختبارات DB2–DB5 لم تُنفَّذ آليًا في CI (لا توجد قاعدة بيانات في بيئة البناء).
> يجب تنفيذها يدويًا على جهاز Windows + PostgreSQL.

---

## 4. اختبارات الأجهزة (ZKTeco)

| # | الاختبار | Expected |
|---|---|---|
| Z1 | اتصال بالجهاز عبر zkemkeeper.dll | Connected |
| Z2 | تنزيل البصمات | نجاح + منع التكرار |
| Z3 | الاستيراد من Excel/CSV | معاينة → التزام |
| Z4 | التحميل التلقائي المجدول | يعمل وفق `Fp.AutoDownloadMinutes` |

---

## 5. اختبارات الأمان والصلاحيات

| # | الاختبار | Expected |
|---|---|---|
| S1 | مستخدم بلا صلاحية يفتح شاشة محمية | رسالة صلاحية واضحة |
| S2 | أزرار الكتابة معطّلة بدون صلاحية | Enabled=false |
| S3 | قفل الشهر يمنع التعديل | MonthLockBLL.EnforceOpen يرفض |
| S4 | الترخيص منتهي | إغلاق النظام عند الإقلاع |
| S5 | تغيير كلمة المرور الافتراضية | إجباري عند أول دخول |

---

## 6. اختبارات الاستبانات (Resolutions)

لكل شاشة رئيسية: اختبار على 5 استبانات:
1. 1024×768
2. 1366×768
3. 1920×1080
4. 2560×1440
5. تصغير/تكبير النافذة يدويًا

التحقق من: لا تداخل، لا اقتطاع، RTL سليم، الأزرار ظاهرة.

---

## 7. سجل النتائج

| التاريخ | الجهاز | البيئة | النتيجة | الملاحظ |
|---|---|---|---|---|
| — | — | — | — | — |

> تُملأ عند التنفيذ الفعلي على جهاز Windows.
