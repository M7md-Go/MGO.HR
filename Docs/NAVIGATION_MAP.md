# NAVIGATION_MAP.md — خريطة التنقل: الواقع الحالي والتنظيم المستهدف

مخرج المرحلة 2 (ENT2b). **تحديث ENT3 (`60e8daa`): التنظيم المستهدف أدناه مُنفَّذ في FrmMain.cs بعد اعتماد المالك الصريح (المجموعات الثماني + قوائم فرعية ثانوية) — المعرّفات والمفاتيح وF5/F6/F7 تحقق برمجيًا بلا أي فرق عن خط الأساس.**

الأصل: وثيقة تصميم فقط — لا تغيير كود. مرجع الواقع: قراءة كاملة لـ `BuildMenu` في `HR.UI/UI/FrmMain.cs` (أسطر 138–330) على `d0d90db`، متقاطعة مع `FORM_FUNCTION_MATRIX.md` من المرحلة 1.

الآلية الهيكلية (مُثبتة): كل عنصر قائمة = `NavItem(id, label, perms[])` → `StoreAndMenu` → إن كان للمستخدم أي مفتاح من المجموعة (أو كانت المجموعة فارغة) يُربط النقر بـ `OpenModule(id)`؛ وإلا يبقى **ظاهرًا معطّلًا** (لا يُخفى). القوائم الثلاث غير المرتبطة بـ OpenModule (تغيير كلمة المرور، تسجيل الخروج، إنهاء البرنامج) مربوطة بمعالجات مباشرة، وكذلك الحوارات (dbsettings، datatransfer، about، developer) والمُرخَّصة عبر `HasAnyPermission` داخل المعالج.

---

## 1. الخريطة كما هي مُنفَّذة (8 تبويبات علوية)

### 1. ملف
| العنصر | المعرف | مفاتيح الصلاحية | الاختصار | الوجهة |
|---|---|---|---|---|
| لوحة التحكم | `dashboard` | — (الجميع) | F5 | FrmDashboard |
| مركز التنبيهات | `alerts` | — (الجميع) | F7 | FrmAlerts |
| النسخ الاحتياطي والاستعادة | `backup` | Backup.Execute, Backup.Restore | — | FrmBackupRestore |
| المستخدمون والصلاحيات | `users` | Users.Manage | — | FrmUsers |
| إدارة الأدوار | `roles` | Users.Manage, Roles.Manage | — | FrmRoles |
| الإعدادات | `settings` | Settings.Manage | — | FrmSettings |
| إعدادات الطباعة والشعارات | `printsettings` | Settings.Manage, Print.Manage | — | FrmPrintSettings |
| سجل الدخول | `logins` | Audit.View | — | FrmLoginHistory |
| أقفال الأشهر | `monthlocks` | System.MonthLock, Schedule.Approve | — | FrmMonthLocks |
| سجل العمليات | `audit` | Audit.View | — | FrmAuditLog |
| تغيير كلمة المرور / تسجيل الخروج / إنهاء البرنامج | — | بلا (جميع المستخدمين) | — | حوارات مباشرة |

### 2. الموظفين
| العنصر | المعرف | مفاتيح الصلاحية | الوجهة |
|---|---|---|---|
| إدارة الموظفين | `employees` | Employees.View/Add/Edit/Archive/Delete | FrmEmployees |
| أرشيف الموظفين | `archive` | Archive.Execute | FrmArchive |
| الهيكل التنظيمي | `org` | Org.Manage | FrmLookupManager |
| الورديات | `shifts` | Org.Manage | FrmShifts |
| سجل تاريخ الموظف | `emphistory` | Employees.History + Add/Edit/Archive/Delete | FrmEmployeeHistory |

### 3. الإجازات
| العنصر | المعرف | مفاتيح الصلاحية | الوجهة |
|---|---|---|---|
| طلبات الإجازات | `leaves` | Leaves.Approve, Leave.Create, Leaves.Edit | FrmLeaves |
| الإجازات طويلة المدة | `longleaves` | Leaves.Approve, Leave.Create | FrmLongLeaves |
| المأموريات | `missions` | Missions.Approve, Mission.Create | FrmMissions |
| الجزاءات | `penalties` | Penalties.Add | FrmPenalties |
| أنواع الإجازات | `leavetypes` | Org.Manage | FrmLeaveTypes |
| أنواع الإجازات الطويلة | `longleavetypes` | Org.Manage | FrmLongLeaveTypes |
| إدخال أرصدة الموظفين (فردي أو جماعي) | `balanceentry` | Leaves.Approve, Leaves.Balances | FrmBalanceEntry |
| الأذونات بالساعات | `leavepermissions` | Leaves.Permissions, Leaves.Approve | FrmLeavePermissions |
| العمل بعض الوقت | `parttime` | Leaves.PartTime | FrmPartTime |
| سياسات الإجازات | `leavepolicies` | Leaves.Policy | FrmLeavePolicies |
| السنوات المالية | `fiscalyears` | Leaves.Approve, Leaves.Balances | FrmFiscalYears |
| إدارة الترحيل | `carryforward` | Leaves.Adjust | FrmCarryForward |

### 4. الجداول الشهرية
| العنصر | المعرف | مفاتيح الصلاحية | الاختصار | الوجهة |
|---|---|---|---|---|
| الجدول الشهري (توزيع الورديات) | `monthly` | Schedule.Edit, Schedule.Approve, Schedule.Unlock | F6 | FrmMonthlySchedule |
| تعديل جدول موظف لأيام محددة | `empschedule` | Schedule.Edit, Schedule.Approve, Schedule.Unlock | — | FrmEmployeeSchedule |
| طلبات تعديل الورديات (بعد الاعتماد) | `schedchanges` | Schedule.Edit, Schedule.Approve, Schedule.Unlock | — | FrmScheduleChanges |
| قوالب أنظمة العمل الثابتة (ENT2) | `rottemplates` | Schedule.RotationManage | — | FrmRotationTemplates |

### 5. التقارير
| العنصر | المعرف | مفاتيح الصلاحية | الوجهة |
|---|---|---|---|
| مركز التقارير (المعاينة والطباعة والتصدير) | `reports` | Reports.View | FrmReports |

### 6. الحضور والانصراف والإعدادات
| العنصر | المعرف | مفاتيح الصلاحية | الوجهة |
|---|---|---|---|
| محرك الحضور | `attengine` | Attendance.Engine, Attendance.Edit | FrmAttendanceCalc |
| الأجهزة والبصمة | `devices` | Devices.Manage, Fingerprint.Download, Fingerprint.ReadUsers | FrmDevices |
| سجلات البصمات | `fplogs` | Devices.Manage, Fingerprint.Download, Fingerprint.ReadUsers | FrmFingerprintLogs |
| استيراد بصمات من Excel | `fpimport` | Fingerprint.Import | FrmFingerprintImport |
| العطل الرسمية | `holidays` | Attendance.Holidays/Edit/ApproveAdjust, Reports.View | FrmPublicHolidays |
| العمل الإضافي | `overtime` | Attendance.Overtime, Overtime.Approve, Attendance.Edit, Reports.View | FrmOvertime |
| تصحيحات الحضور اليدوية | `adjustments` | Attendance.Edit, Attendance.ApproveAdjust, Reports.View | FrmAdjustments |
| سجل استثناءات الحضور | `attexceptions` | Attendance.Edit, Attendance.ApproveAdjust, Reports.View | FrmAttendanceExceptions |

### 7. إدارة قاعدة البيانات
| العنصر | المعرف | مفاتيح الصلاحية | الوجهة |
|---|---|---|---|
| معلومات ومراقبة قاعدة البيانات | `dbinfo` | Settings.Manage, Database.Manage | FrmDbInfo |
| استعراض الجداول | `dbtables` | Settings.Manage, Database.Manage | FrmDbTables |
| تنظيف السجلات القديمة | `dbcleanup` | Settings.Manage, Database.Cleanup | FrmDataCleanup |
| توليد بيانات تجريبية | `demo` | Settings.Manage | FrmDemoData |
| نوع قاعدة البيانات وإعدادات الاتصال | — (حوار) | Database.Manage, Settings.Manage (داخل المعالج) | FrmDatabaseSettings |
| نقل البيانات من Access إلى PostgreSQL | — (حوار) | نفس المفاتيح | FrmDataTransfer |
| الترخيص والتفعيل (نُقل هنا في ENT2) | `license` | عبر OpenModule (بوابة FrmLicense الداخلية) | FrmLicense |

### 8. عن النظام والمطوّر
| العنصر | الوجهة | ملاحظة |
|---|---|---|
| عن النظام | FrmAbout (حوار) | — |
| المطوّر | فتح رابط المستودع | — |

**ملاحظة هيكلية موثقة:** الفواصل داخل القوائم تلخّص تقسيمًا وظيفيًا ضمنيًا موجودًا اليوم لكنه غير معلن: ملف = (رئيسية | إدارة | سجلات | جلسة)؛ الإجازات = (طلبات | معاملات | تعريفات وأرصدة).

---

## 2. التنظيم المستهدف (المخطط §3.2) — 8 مجموعات

**قاعدة عدم الخلط:** إعدادات النظام وقاعدة البيانات والمستخدمون تنتقل إلى المجموعات الإدارية ولا تبقى وسط العمليات اليومية. لا يُنقل عنصر قبل اعتماد هذا الملف؛ كل مجموعة تُنظَّم داخليًا بحسب الوظيفة (قوائم فرعية أو فواصل).

### المجموعات الثماني المقترحة

**1) الرئيسية** — dashboard، alerts. *(كما هي اليوم داخل «ملف»)*

**2) شؤون العاملين** — employees، archive، org، emphistory. *(نقل emphistory من موضعها الحالي فقط تنظيميًا؛ shifts تنتقل إلى الجداول لأنها وظيفة جداول لا شؤون عاملين)*

**3) الجداول والدوام** — shifts، monthly (F6)، empschedule، schedchanges، rottemplates، monthlocks. *(شفتس من الموظفين؛ أقفال الأشهر من «ملف» — فهي بوابة دورة حياة الجدول Draft→Review→Approved→Locked حسب المخطط §5.3، وصلاحيتها الحالية {System.MonthLock, Schedule.Approve} تبقى كما هي)*

**4) الحضور والانصراف** — attengine، devices، fplogs، fpimport، holidays، adjustments، attexceptions. *(العطل الرسمية هنا — خيارها الأول في خريطة المخطط §6؛ الإضافي ينتقل للمعاملات)*

**5) الإجازات** — leaves، longleaves، leavetypes، longleavetypes، balanceentry، leavepermissions، parttime، leavepolicies، fiscalyears، carryforward. *(مطابقة لخريطة المخطط §6؛ المأموريات والجزاءات تخرجان إلى المعاملات الإدارية)*

**6) المعاملات الإدارية** — missions، penalties، overtime. *(مجموعة جديدة: المأموريات والجزاءات من «الإجازات»، والعمل الإضافي من «الحضور» — مطابق للمخطط §5.6 و§5.7)*

**7) التقارير** — reports. *(كما هي؛ التوسيع الداخلي في مرحلة 7)*

**8) إدارة النظام** — users، roles، settings، printsettings، logins، audit، backup، dbinfo، dbtables، dbcleanup، demo، dbsettings (حوار)، datatransfer (حوار)، license، + جلسة (تغيير كلمة المرور/تسجيل الخروج/إنهاء البرنامج) + عن النظام. *(إدارة قاعدة البيانات وعن النظام يُدمجان هنا، والسجلات الأمنية logins/audit تنتقل من «ملف» — فالمخطط §5.9 و§5.10 يضعانها مع الأدوار الإدارية. «المستخدمون والأمان» (§5.9) قسم داخلي من هذه المجموعة: users/roles/logins/audit/تغيير كلمة المرور.)*

### جدول الفروقات (الهجرة) — كل عنصر: من أين إلى أين

| المعرف | من (الحالي) | إلى (المستهدف) | نوع الحركة |
|---|---|---|---|
| dashboard, alerts | ملف | الرئيسية | نقل تبويب |
| employees, archive, org | الموظفين | شؤون العاملين | بقاء بالاسم الجديد |
| emphistory | الموظفين | شؤون العاملين | إعادة ترتيب داخلي |
| shifts | الموظفين | الجداول والدوام | **نقل عبر المجموعات** |
| monthly, empschedule, schedchanges, rottemplates | الجداول الشهرية | الجداول والدوام | بقاء بالاسم الجديد |
| monthlocks | ملف | الجداول والدوام | **نقل عبر المجموعات** |
| attengine, devices, fplogs, fpimport, adjustments, attexceptions | الحضور والانصراف والإعدادات | الحضور والانصراف | بقاء |
| holidays | الحضور والانصراف والإعدادات | الحضور والانصراف | بقاء (خيار أول في §6) |
| leaves, longleaves, leavetypes, longleavetypes, balanceentry, leavepermissions, parttime, leavepolicies, fiscalyears, carryforward | الإجازات | الإجازات | بقاء |
| missions, penalties | الإجازات | المعاملات الإدارية | **نقل عبر المجموعات** |
| overtime | الحضور والانصراف والإعدادات | المعاملات الإدارية | **نقل عبر المجموعات** |
| reports | التقارير | التقارير | بقاء |
| users, roles, settings, printsettings, backup | ملف | إدارة النظام | **نقل عبر المجموعات** |
| logins, audit | ملف | إدارة النظام (قسم المستخدمين والأمان) | **نقل عبر المجموعات** |
| dbinfo, dbtables, dbcleanup, demo, dbsettings, datatransfer, license | إدارة قاعدة البيانات | إدارة النظام (قسم الصيانة التقنية) | دمج مجموعات |
| about, developer, changepassword, logout, exit | عن النظام / ملف | إدارة النظام (قسم الجلسة والمعلومات) | دمج مجموعات |

**عدد العناصر المنقولة عبر المجموعات: 12 (shifts, monthlocks, missions, penalties, overtime, users, roles, settings, printsettings, backup, logins, audit) + دمج مجموعتين كاملتين (إدارة قاعدة البيانات، عن النظام). لا حذف ولا إخفاء لأي عنصر؛ المعرفات والمفاتيح والنوافذ كلها تبقى كما هي — هذه حركة قوائم فقط (المرحلة 3).**

### الترتيب النهائي المستهدف للتبويبات (RTL يمين→يسار)
الرئيسية · شؤون العاملين · الجداول والدوام · الحضور والانصراف · الإجازات · المعاملات الإدارية · التقارير · إدارة النظام — مطابق تمامًا لتسلسل المخطط §3.2.

### قواعد التنفيذ عند الاعتماد (تُطبَّق في المرحلة 3)
1. لا تُفتح نوافذ أو تعريفات جديدة — نقل NavItem فقط داخل BuildMenu.
2. مفاتيح الصلاحيات تبقى حرفيًا كما هي في هذا الملف (أي تغيير = قرار منفصل موثق بموافقة).
3. F5/F6/F7 تبقى على dashboard/monthly/alerts.
4. الأدوار القديمة تتأثر بالترتيب الجديد؟ لا — القوائم مبنية من الصلاحيات، لا من التبويب.
5. كل حركة تُثبَّت باختبار نظيف إن أضفنا ثابتًا للتنقل، وإلا فمراجعة بصرية موثقة بالصور في التقرير.

---

## 3. الواقع المنفَّذ (المرحلة الثانية 6.2–6.8) — تحديث على الأساس الفعلي

القسمان 1–2 أعلاه هما الـblueprint المحفوظ كما هو (مرجع `d0d90db`). هذا القسم يوثّق التنفيذ الفعلي في FrmMain.cs بعد المرحلة الثانية، بمرجعية كومِيتات الأدلة على PR #1: `82c3515` (6.2)، `6e3ca73`+`279957f` (6.3 — إعادة تصميم FrmMain)، `b1829bd` (6.4)، وحدات 6.5، `c20699b` (6.7-أ)، `064da88` (6.8-أ)، `eaee17f` (6.8-ب).

### 3.1 الجماعات الثمانية كما نُفِّذت (Ctrl+1..8)

ترتيب التبويبات العلوية مطابق للتنظيم المستهدف في §2 أعلاه، وكل مجموعة لها اختصار:

| # | المجموعة | الاختصار |
|---|---|---|
| 1 | الرئيسية | Ctrl+1 |
| 2 | شؤون العاملين | Ctrl+2 |
| 3 | الجداول والدوام | Ctrl+3 |
| 4 | الحضور والانصراف | Ctrl+4 |
| 5 | الإجازات | Ctrl+5 |
| 6 | المعاملات الإدارية | Ctrl+6 |
| 7 | التقارير | Ctrl+7 |
| 8 | إدارة النظام | Ctrl+8 |

اختصارات العناصر المنفَّذة: F5 = لوحة التحكم (`dashboard`)، F6 = الجدول الشهري (`monthly`)، F7 = مركز التنبيهات (`alerts`)، F8 = مساحة الاعتماد (`approvals`). هذه الاختصارات كانت «مستهدفة» في §2.5 من WORKSPACE_BEHAVIOR.md — أصبحت منفَّذة في 6.3.

### 3.2 آلية الصلاحيات — محفوظة حرفيًا

`NavItem(id, label, perms[])` → `StoreAndMenu` → `HasAnyPermission` كما في الأساس. **لا تغيير في البوابة**: صلاحيات BLL هي الحماية الحقيقية وما في القوائم عرض فقط.

### 3.3 انحراف مقصود موثَّق: الإخفاء الكلي بدل «ظاهرًا معطلًا»

الـblueprint أعلاه ينص: «وإلا يبقى ظاهرًا معطلًا (لا يُخفى)». المرحلة الثانية (6.3 — `6e3ca73`+`279957f`) طبَّقت **قاعدة أصرم عمدًا** عبر `HideUnauthorizedAndEmpty` (تكرارية على كامل الشجرة):

- العنصر غير المصرَّح به يُخفى كليًا (`Available = false`) لا يُظهر معطلًا.
- المجموعة التي لم يعد لها أي ابن مرئي تُخفى كليًا ويُصفَّر اختصارها (`ShortcutKeys = Keys.None`) حتى لا يبقى اختصارًا ميتًا.
- الفواصل المعلّقة (فاصل بلا عناصر مرئية قبله/بعده) تُخفى.
- القرار: انحراف مقصود عن نص الـblueprint لتقليل الضجيج البصري لمستخدم صلاحياته محدودة؛ القاعدة القديمة محفوظة أعلاه كسجل تاريخي للتصميم.

### 3.4 OpenModule وإعادة الاستخدام عبر Tag

`OpenModule(id)`: إن وُجد ابن MDI سابق بـ`Tag == id` يُعاد تفعيله فقط (بلا إنشاء نسخة جديدة)، وإلا يُنشأ من switch ويسجَّل `form.Tag = id`؛ و`ShowForm` يحظر تكرار نفس `Type` حتى لو فُتحت بمعرِّف مختلف — طبقتا منع التكرار كما في §1 من WORKSPACE_BEHAVIOR.md.

### 3.5 شريط الحالة السبعي (6.3)

`BuildStatusBar` المنفَّذ يعرض سبعة مؤشرات: المستخدم (ومعه «مسؤول النظام» للدور الإداري) · الجهاز (`MachineName`) · آخر نسخة احتياطية · التنبيهات (نقرها يفتح `alerts`، لونها `StatusWarn` عند وجود تنبيهات، وToast سفلي عند ورود تنبيه جديد) · قاعدة البيانات (`DatabaseBLL.ActiveEngineName()`) · الاتصال (فحص دوري 60 ثانية: متصل/منقطع) · الساعة (`yyyy-MM-dd HH:mm`).

### 3.6 الهوية والشعار والدور الوظيفي (6.3)

ترويسة FrmMain تحمل الشعار والعنوان بلون الهوية `HeaderColor`، مع الدور الوظيفي للمستخدم الحالي — داخل حدود «العرض فقط» (الأمن في BLL).
