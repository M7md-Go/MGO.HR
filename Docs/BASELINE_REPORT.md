# BASELINE_REPORT.md — خط الأساس المرجعي لـ MGO.HR قبل التطور المؤسسي

نوع الوثيقة: مخرج المرحلة 0 من مخطط المنتج المؤسسي (تثبيت خط الأساس)
النسخة المرجعية: v2.3.9 — الالتزام `240d01e` على فرع `vibe/moderntime2-phase1-audit-5a98c5`
تاريخ التثبيت: 2026-12-13
قاعدة الوثيقة: قراءة الكود الفعلي في HEAD — لا ادعاءات بلا فحص. هذه وثيقة قراءة فقط؛ لا تعديل برمجي في هذه المرحلة.

---

## 1. بناء الحل والاختبارات (الحالة الفعلية الموثقة)

| البند | الحالة |
|---|---|
| بناء الحل الكامل Release | ✔ أخضر في CI (التشغيل #49071273095 على `240d01e` — بناء الحل كاملًا ثم تشغيل QA ثم حزم الأصول الثلاثة) |
| اختبارات الانحدار النقية | ✔ **153/153** (`Passed: 153, Failed: 0, Total: 153`) |
| تحذيرات البناء | **3 تحذيرات قائمة** من تشغيل CI #49164019676 — كلها CS0108 (إخفاء عضو موروث، قديمة لا جديدة): `FrmLookupManager.LookupEditDialog.Name` يخفي `Control.Name` (سطر 427)، `ReasonDialog.Show(IWin32Window)` يخفي `Form.Show` (سطر 74)، `FrmCompanyDialog.CompanyName` يخفي `Control.CompanyName` في LicenseStudio (سطر 13). لا تحذيرات جديدة ناتجة عن هذا الإرسال — التفصيل الكامل في المرحلة 1 |
| حالة Access | المخطط المرجعي `Database/ModernTime_Schema.sql` — 49 عبارة CREATE TABLE؛ اختبار تكامل فعلي **لم يُنفَّذ** (لا محرك Jet في بيئة التطوير أو CI) — موثق صادقًا |
| حالة PostgreSQL | المخطط `Database/PostgreSQL_Schema.sql` — 50 عبارة CREATE TABLE؛ تعريف Npgsql وقت التشغيل؛ اختبار تكامل فعلي **لم يُنفَّذ** — موثق صادقًا |
| نسخة مرجعية قابلة للرجوع | الوسم `v2.3.9` على `240d01e` — أصول الإصدار الثلاثة منشورة (ModernTime.zip + MGO.HR-Setup.exe + LicenseStudio.zip) |

---

## 2. البنية البرمجية الفعلية (المشاريع الثمانية — بلا مشاريع جديدة)

| المشروع | الحالة الفعلية |
|---|---|
| HR.Entities | كيانات مشتركة |
| HR.Helpers | AppContext (الجلسة والصلاحيات fail-safe)، Logger، PasswordHasher (PBKDF2/SHA-256+salt بمقارنة ثابتة الزمن)، TimeHelper |
| HR.DAL | 26 ملفًا جذريًا + مجلدات Abstractions / Common / LeaveManagement / Providers (Access + PostgreSQL + مترجم SQL) / Schema (DbInitializer، ترحيلات SchemaVersion، ترقيات PG تلقائية مضافة فقط) |
| HR.BLL | ~40 كلاسًا في مجلدات: Attendance / Backup / Common / Employees / Fingerprint / LeaveEngine / LeaveManagement / Leaves / Licensing / Permissions / Schedules — صفر عمليات كتابة بلا حارس صلاحية (مثبت بـ SG1–SG3) |
| HR.Services | مجلدات Attendance / Dashboard / Excel / Fingerprint / Reports — محركات الحساب والحرس داخل محرك التقارير (N1) |
| HR.UI | WinForms .NET 4.8 — 83 ملف `Frm*.cs` في UI/ (منها 3 partials للجدول الشهري، أي ~80 شاشة فعلية) + 9 مساعدات مشتركة (Theme، MenuIcons بـ 41 أيقونة GDI+، GridPrintHelper، ReasonDialog، PrintOptions، BarChartPanel، DatabaseSetupPanel، EmployeeResolve، UserNames) |
| HR.Tests | 20 ملفًا، 153 اختبارًا نقيًا (TestRunner/Check بلا إطار خارجي)، مسجلة في Program.cs |
| LicenseStudio | استوديو الترخيص المستقل |

الأرقام الحجمية (سطور): HR.BLL ≈ 9,300+ | HR.UI/UI ≈ 23,500+ | HR.DAL ≈ 7,800+.

---

## 3. النافذة الرئيسية والتنقل (الواقع الحالي)

`FrmMain` (707 سطرًا) يوفر: شريط تنقل علوي RTL بـ **8 مجموعات**، **مساحة تبويبات عمل** (TabControl مرسومًا يدويًا مع OpenModule بالمعرف، معالجة التكرارات والإغلاق)، لوحة تحكم، مركز تنبيهات، F5/F6/F7 اختصارات.

القائمة الفعلية (كل عنصر مُبوَّب بالصلاحيات عبر NavItem/AnyPermitted):

1. **ملف**: لوحة التحكم، مركز التنبيهات، النسخ الاحتياطي والاستعادة (Backup.Execute/Restore)، المستخدمون والصلاحيات (Users.Manage)، إدارة الأدوار (Users.Manage/Roles.Manage)، الإعدادات (Settings.Manage)، إعدادات الطباعة والشعارات (Settings.Manage/Print.Manage)، سجل الدخول (Audit.View)، سجل العمليات (Audit.View)، تغيير كلمة المرور، تسجيل الخروج، إنهاء.
2. **الموظفين**: إدارة الموظفين، أرشيف الموظفين (Archive.Execute)، الهيكل التنظيمي (Org.Manage)، الورديات (Org.Manage)، سجل تاريخ الموظف (Employees.History...).
3. **الإجازات**: طلبات الإجازات، الإجازات طويلة المدة، المأموريات، الجزاءات، أنواع الإجازات، أنواع الإجازات الطويلة، إدخال الأرصدة فردي/جماعي (Leaves.Balances).
4. **الجداول الشهرية**: الجدول الشهري (F6)، تعديل جدول موظف لأيام محددة، طلبات تعديل الورديات بعد الاعتماد.
5. **التقارير**: مركز التقارير (معاينة/طباعة/تصدير) — 24 تقريرًا بحرس داخل المحرك.
6. **الحضور والانصراف والإعدادات**: محرك الحضور، الأجهزة والبصمات، سجلات البصمات (+ إدخال يدوي Fingerprint.ManualEntry)، استيراد بصمات من Excel، العطل الرسمية، العمل الإضافي، التصحيحات اليدوية، سجل الاستثناءات.
7. **إدارة قاعدة البيانات** (Settings.Manage/Database.Manage): معلومات ومراقبة، استعراض الجداول (يفتح البنية/البيانات منه)، تنظيف السجلات القديمة، بيانات تجريبية، نوع قاعدة البيانات وإعدادات الاتصال، نقل البيانات Access→PostgreSQL.
8. **عن النظام والمطور**.

نوافذ موجودة لا تظهر مباشرة في القائمة: شاشات التحرير المنبثقة (Edit dialogs: FrmLeaveEdit، FrmShiftEdit، FrmUserEdit، ...)، FrmLogin وFrmSplash (قبل القائمة)، وFrmDbStructure/FrmDbTableData تُفتح من FrmDbTables — طبيعي ومتسق مع النمط.

---

## 4. الصلاحيات (الواقع الحالي)

- المصفوفة **Driven من قاعدة البيانات** (default-deny تُحمَّل عند الدخول؛ المدير يمر دائمًا؛ الفارغ/null يُرفض — مثبت SG1/SG2).
- 134 مفتاحًا مرصودًا في الكود عبر ~16 مجموعة (Employees.*، Attendance.*، Schedule.*، Leaves/Leave.*، Fingerprint.*، Backup.*، Database.*، Users.*، Roles.*، Audit.*، Reports.View، Org.*، Print.*، Missions.*، Penalties.*، Overtime.*، Archive.Execute...).
- ملاحظة صدق: المسح السطحي يخلط مفاتيح صلاحيات حقيقية مع مفاتيح إعدادات ذات الصيغة نفسها (مثل Print.HeaderText وBackup.AutoEnabled هي إعدادات) — التصنيف الدقيق يُنجز في المرحلة 1 (FORM_FUNCTION_MATRIX).
- حارس مزدوج: تعطيل العنصر في الواجهة **و** تحقق إلزامي في BLL أول عبارة (مثبت SG3).

---

## 5. ملاحظات أولية موثقة (قراءة، لا قرار)

1. **قوالب التدوير** محفوظة حاليًا كسلسلة في إعدادات `Sch.RotationTemplates` بالصيغة `CODE:count` — والعدد يُحلَّل ويُصحَّح ثم **لا يُطبَّق** (يوم واحد لكل عنصر). القرار المفتوح المعلق من SC5b2 + اتجاه المستخدم لجدول مستقل بالقاعدة — **بانتظار الاعتماد**، ولا يُنفَّذ ضمن مخطط الواجهة إلا بالتوازي معه بعد الموافقة.
2. **ملف الموظف** موجود كشاشات متفرقة (FrmEmployees + FrmEmployeeEdit + FrmEmployeeHistory + FrmEmployeeFiles) — تجميعه كمركز عرض بأقسامه الأحد عشر (5.2 من المخطط) فجوة تصميم UI تُعالج في المراحل 2–4.
3. **دورة حياة الجدول** Draft→Review→Approved→Locked موجودة جزئيًا (ScheduleApprovals + Schedule.Submit/Approve/Reject + Schedule.Lock/Unlock) — التدقيق الكامل في المرحلة 5.
4. **الفصل بين البصمة الخام والنتيجة والتعديل اليدوي** موجود مبدئيًا (FingerprintLogs خام / محرك الحضور / FrmManualPunch وFrmAdjustments بتدقيق وسبب) — التدقيق الكامل في المرحلة 5.
5. FrmAlerts وFrmDashboard موجودان — تطويرهما (مركز التنبيهات والمهام المعلقة حسب الصلاحيات) في المرحلة 3.

---

## 6. المخاطر وخطوات التراجع

- **المرجع الثابت**: أي انحراف يُقارن بوسم `v2.3.9`؛ التراجع = إعادة الإصدار من الأصول المنشورة أو `git checkout v2.3.9`.
- **لا تكامل فعلي مع القاعدتين في بيئة التطوير**: أي مرحلة مستقبلية تمس طبقة البيانات يجب أن تُرحَّل بترحيل مضاف-فقط (نفس نمط SchemaMigrationRunner) وتُختبر يدويًا على القاعدتين عند توفر البيئة — بند في معايير القبول (11 من المخطط).
- **لا تعديل قواعد عمل بلا موافقة**: قرار قوالب التدوير مثال حي — معلق لموافقة صريحة.

---

## 7. الخطوة التالية

المرحلة 1 — جرد الوظائف: مراجعة كل Form وأزراره وأحداثه وربطها بـ BLL/DAL/الجداول/الصلاحيات، وتصنيف الوظائف (منفذة/جزئية/مخفية/مكررة/مهجورة) — مخرجاتها: ENTERPRISE_FEATURE_INVENTORY.md وFORM_FUNCTION_MATRIX.md وFEATURE_GAPS.md. تنتظر أمر «أكمل».
