# توثيق الشاشات — الوحدة: الأمن والصلاحيات (المرحلة التاسعة — بند 9-أ)

> النموذج المعتمد §7 من مخطط المنتج المؤسسي: وثيقة مكتوبة من قراءة فعلية للكود المصدري
> لشاشات الأمن الثماني (FrmUsers وFrmUserEdit وFrmRoles وFrmRoleEdit وFrmPermissions
> وFrmLoginHistory وFrmAuditLog وFrmChangePassword) وليست من أسماء النوافذ. المصدر: فرع الكود
> `vibe/moderntime2-phase1-audit-5a98c5` (آخر كومِيت `7cfc11b`) — 8 ملفات بمجموع 1917 سطرًا
> (FrmUsers 368، FrmPermissions 485، FrmUserEdit 258، FrmAuditLog 217، FrmRoles 209،
> FrmLoginHistory 173، FrmChangePassword 113، FrmRoleEdit 94)؛ كل الأرقام والأدلة أدناه من الكود الحرفي.
> FrmLogin (132 سطرًا) مستثنى من هذه الوحدة لأنه وُثّق سلفًا ضمن SYSTEM.md §5.
> عائلتا التحرير المتشابهتان بنيويًا دُمجتا في قسم واحد لكل عائلة (نمط LEAVES.md):
> FrmUsers+FrmUserEdit وFrmRoles+FrmRoleEdit.
> لا قرار صلاحيات معلَق في هذه الوحدة: كل البوابات ظاهرةً في UI وخلفيًا في BLL.
> ملاحظة تشفير: تخزين كلمات المرور الرائج PBKDF2 (v2: «PBKDF2$<iterations>$<hash-hex>» —
> HR.Helpers/PasswordHasher.cs:9-20) مع تحقق شفاف من الصيغة القديمة v1 (SHA-256+salt)
> وترقية تلقائية للصف بعد أول دخول ناجح (UserBLL.cs:26)؛ docstring FrmUsers
> الذي يقول SHA-256+salt قديم ولا يعكس الصيغة الرائجة.

---

## 1. FrmUsers + FrmUserEdit — إدارة المستخدمين (عائلة دمج)

| # | العنصر | الوصف كما هو مبني |
|---|---|---|
| 1 | اسم الشاشة | FrmUsers («إدارة المستخدمين — أدوار، إيقاف/تفعيل، فتح الحساب، إعادة تعيين كلمة مرور») + حوار FrmUserEdit («مستخدم جديد»/«تعديل مستخدم») |
| 2 | الوحدة الرئيسية | الأمن والصلاحيات (مفتاح OpenModule `users` — FrmMain.cs:830)؛ FrmUserEdit حوار داخلي بلا NavItem |
| 3 | الغرض | دورة حياة الحساب: إنشاء مستخدم، تعديل ملفه، إيقاف/تفعيل، فتح حساب مقفول، إعادة تعيين كلمة مرور إداريًا، وفتح مصفوفة الصلاحيات |
| 4 | المستخدمون المستهدفون | مسؤولو النظام وأصحاب «Users.Manage» أو «Roles.Manage» |
| 5 | الصلاحيات المطلوبة | الأزرار الستة كلها خلف `canManage = AppContext.HasAnyPermission({"Users.Manage","Roles.Manage"})` (FrmUsers.cs:114-120)؛ الحماية الفعلية في UserBLL خلف «Users.Manage» (:182/241/248/274/303/310/435/469/520) وبوابات مزدوجة (Users.Manage\|Roles.Manage) (:296/324/345/360/388/492) |
| 6 | مصادر البيانات | `UserBLL.ListUsers()` (FrmUsers.cs:137)، `UserBLL.SetDisabled` (:233)، `UserBLL.Unlock` (:257)، `UserBLL.ResetPassword` (:291)؛ الحوار: `UserBLL.GetRoles()` و`OrganizationBLL.Departments(true)` (FrmUserEdit.cs:166/195)، `UserBLL.CreateUser` (:239)، `UserBLL.UpdateUser` (:243) — لا SQL في الواجهة |
| 7 | الإجراءات المتاحة | شريط أدوات بستة أزرار: مستخدم جديد، تعديل، إيقاف/تفعيل (بتأكيد «إيقاف الحساب 'X'؟ لن يتمكن من تسجيل الدخول.»)، فتح الحساب («تم فتح الحساب وإعادة تصفير المحاولات الفاشلة.»)، إعادة تعيين كلمة مرور (تأكيد + PromptPassword)، مصفوفة الصلاحيات → `ShowForm(new FrmPermissions())` (:88)؛ CellDoubleClick = تعديل |
| 8 | الفلاتر | لا فلاتر نصية — القائمة كاملة (ListUsers)؛ الفعلي على مستوى الأعمدة فقط |
| 9 | الأعمدة | Username، FullName، RoleName، DeptName، Status (موقوف=StatusBad، مقفول=StatusWarn، نشط=StatusOk)، FailedLogins، LastLogin («-» عند null، تنسيق yyyy-MM-dd HH:mm) |
| 10 | الحالات | عدّاد نتائج `ListScreens.CreateCountLabel()` (:96) + رسالة فراغ «لا توجد حسابات مستخدمين.» `ListScreens.CreateEmptyLabel` (:108)، التحديث عبر UpdateCount/UpdateEmpty (:178-179)؛ مؤشر حالة عمود Status |
| 11 | رسائل التحقق | الحوار: التحقق من اسم المستخدم/الدور/كلمة المرور داخل UserBLL (CreateUser :180)؛ رسالة PromptPassword: «8 أحرف على الأقل، حروف وأرقام» (حوار 360×150)؛ نمط Reload: BusinessException→ShowError، غيرها→Logger.LogError("FrmUsers.Reload")+رسالة عامة |
| 12 | الشاشات المرتبطة | FrmPermissions (:88)، FrmUserEdit، FrmMain (إخفاء غير المصرّح كليًا — 6.3)، FrmAuditLog (الإعادة الإدارية تُسجَّل «في سجل العمليات» نص التأكيد) |
| 13 | التقارير المرتبطة | لا تقارير مخصصة في هذه الشاشة |
| 14 | قواعد العمل | الإيقاف يمنع تسجيل الدخول دون حذف؛ فتح الحساب يصفّر المحاولات الفاشلة؛ الإعادة الإدارية تولّد كلمة مرور مؤقتة تفرض تغييرًا إلزاميًا عند الدخول (S-01 عبر MustStillChangePassword — UserBLL.cs:554)؛ الحوار: الإضافة تجمع username/fullname/role/department/initial password، والتعديل يحدّث الملف فقط (docstring FrmUserEdit.cs:11-16) — كلمات المرور لا تُعدَّل من التعديل بل عبر «تغيير كلمة المرور» أو الإعادة الإدارية |
| 15 | حالة التنفيذ الحالية | كاملة — 6.5 مطبق (عداد/فراغ عبر ListScreens) و6.2 (Theme) ومؤشرات الحالة |
| 16 | التغييرات المقترحة | لا فجوة وظيفية موثّقة (§1-ط)؛ docstring FrmUsers (SHA-256+salt) قديم ويُوصى بتحديثه نصيًا لاحقًا دون تغيير سلوك |

---

## 2. FrmRoles + FrmRoleEdit — إدارة الأدوار (عائلة دمج)

| # | العنصر | الوصف كما هو مبني |
|---|---|---|
| 1 | اسم الشاشة | FrmRoles («إدارة الأدوار») + حوار FrmRoleEdit («دور جديد»/«إعادة تسمية الدور») |
| 2 | الوحدة الرئيسية | الأمن والصلاحيات (مفتاح OpenModule `roles` — FrmMain.cs:857)؛ FrmRoleEdit حوار داخلي بلا NavItem |
| 3 | الغرض | إدارة الأدوار: إنشاء دور، إعادة تسمية، حذف، ومنح الصلاحيات للدور عبر مصفوفة الصلاحيات |
| 4 | المستخدمون المستهدفون | مسؤولو النظام وأصحاب «Roles.Manage» |
| 5 | الصلاحيات المطلوبة | حماية فعلية في UserBLL: CreateRole/RenameRole/DeleteRole خلف (Users.Manage\|Roles.Manage) (:345/360/388) وSetRolePermission خلف «Users.Manage» (:490/492)؛ الأدوار الثلاثة المزروعة تكمل نظام الصلاحيات (docstring FrmRoles.cs:15) |
| 6 | مصادر البيانات | `UserBLL.GetRoles()` (FrmRoles.cs:111)، `UserBLL.CountUsersInRole(roleId)` (:125)؛ الحوار: `UserBLL.CreateRole(roleName)` و`UserBLL.RenameRole(roleId, roleName)` (FrmRoleEdit.cs:83/87) — لا SQL في الواجهة |
| 7 | الإجراءات المتاحة | أربعة أزرار: دور جديد (:54)، إعادة تسمية (:59)، حذف (:64، DeleteRole :179)، «منح الصلاحيات…» (:69 → فتح FrmPermissions :195)؛ الحوار: حفظ (AcceptButton) وإلغاء (CancelButton) |
| 8 | الفلاتر / الحقول | الشاشة: لا فلاتر نصية؛ الحوار: حقل واحد «اسم الدور *» بحد MaxLength=50 (FrmRoleEdit.cs) مع تعبئة مسبقة وSelectAll عند إعادة التسمية |
| 9 | الأعمدة | RoleName («الدور»)، Kind («النوع»)، Users («عدد المستخدمين» — CountUsersInRole) (FrmRoles.cs:115-117) |
| 10 | الحالات | عدّاد نتائج ListScreens.CreateCountLabel (:77) + رسالة فراغ «لا توجد أدوار معرّفة.» (:89) بتحديث UpdateCount/UpdateEmpty (:127-128) |
| 11 | رسائل التحقق | التحقق من اسم الدور داخل UserBLL (CreateRole :343)؛ نمط الحوار: BusinessException→Theme.ShowError، غيرها→Logger.LogError("FrmRoleEdit.OnSaveClick")+«حدث خطأ أثناء حفظ الدور.» |
| 12 | الشاشات المرتبطة | FrmRoleEdit (:143/:158)، FrmPermissions (:195)، FrmUsers (تعيين الدور للمستخدم)، FrmMain (الدور الوظيفي في شريط الحالة — 6.3) |
| 13 | التقارير المرتبطة | لا تقارير مخصصة في هذه الشاشة |
| 14 | قواعد العمل | الأدوار الثلاثة المزروعة أساس المصفوفة؛ حذف الدور عبر DeleteRole (UserBLL :386) مع حماية BLL؛ كل دور يُخزَّن باسمه فقط والصلاحيات عبر SetRolePermission |
| 15 | حالة التنفيذ الحالية | كاملة — 6.5 مطبق (عداد/فراغ عبر ListScreens) و6.2 (Theme) |
| 16 | التغييرات المقترحة | لا فجوة وظيفية موثّقة (§1-ط) |

---

## 3. FrmPermissions — مصفوفة الصلاحيات

| # | العنصر | الوصف كما هو مبني |
|---|---|---|
| 1 | اسم الشاشة | FrmPermissions («مصفوفة الصلاحيات» — عنوان داخلي: «صلاحيات الأدوار + التجاوزات على مستوى المستخدم») |
| 2 | الوحدة الرئيسية | الأمن والصلاحيات — تُفتح من FrmUsers (:88) وFrmRoles (:195)؛ بلا NavItem مستقل |
| 3 | الغرض | قسمان: (1) مصفوفة منح/سحب صلاحيات الأدوار، (2) تجاوزات لكل مستخدم (Default/Granted/Revoked) تُمسح بـ«Remove Override» |
| 4 | المستخدمون المستهدفون | مسؤولو النظام (أصحاب «Users.Manage» و«Roles.Manage») |
| 5 | الصلاحيات المطلوبة | SetRolePermission خلف «Users.Manage» (UserBLL :490/492) وSetUserOverride خلفه (:518/520)؛ الأدوار والقوائم عبر GetRoles/GetPermissionsCatalog (بوابات :322/308) |
| 6 | مصادر البيانات | `UserBLL.GetPermissionsCatalog()` (:145)، `UserBLL.GetRoles()` (:167)، `UserBLL.ListUsers()` (:196)، `UserBLL.GetRoleKeys(roleId)` (:255)، `UserBLL.GetUserOverrides(userId)` (:374)، `UserBLL.SetRolePermission` (:342)، `UserBLL.SetUserOverride` (:467) — لا SQL في الواجهة |
| 7 | الإجراءات المتاحة | القسم 1: «تطبيق على الدور» btnApplyRole (:73 → ApplyRoleChanges)؛ القسم 2: «تطبيق التجاوزات» btnApplyUser (:107 → ApplyUserChanges)؛ إزالة التجاوز بالعودة إلى Default (docstring :14-16) |
| 8 | الفلاتر | `_cboRole` (SelectedIndexChanged→LoadRoleMatrix :69) و`_cboUser` (→LoadUserOverrides :103) — DropDownList مفهرسة على المفتاح |
| 9 | الأعمدة | عمود مفتاح الصلاحية (Key)، عمود المنح: «ممنوح» في مصفوفة الدور / «الوضع» في التجاوزات (:293)، عمود «الوضع» mode (:404)؛ `_gridUser.ReadOnly = true` (:134) ويُفتح فقط للأدوار غير Admin (:415) |
| 10 | الحالات | دور Admin للقراءة فقط (CurrentRoleIsAdmin :221/:236؛ منع التعديل :327؛ ReadOnly للمستخدم الهدف Admin :410/:415/:428)؛ معالجة أخطاء بنمط Logger.LogError("FrmPermissions.*") |
| 11 | رسائل التحقق | الحماية والتحقق داخل UserBLL؛ رسائل الأعمال عبر BusinessException من البوابات |
| 12 | الشاشات المرتبطة | FrmUsers (:88)، FrmRoles (:195)، FrmMain (تطبيق فعّال عبر GetEffectivePermissions — UserBLL.cs:114) |
| 13 | التقارير المرتبطة | لا تقارير مخصصة |
| 14 | قواعد العمل | Admin يملك كل الصلاحيات ولا يُعدَّل (docstring :14، IsAdmin)؛ التجاوز ثلاثي الحالة (Default/Granted/Revoked عبر bool? — SetUserOverride :518)؛ الفعّال = منح الدور + التجاوز (GetEffectivePermissions :114) |
| 15 | حالة التنفيذ الحالية | كاملة — 6.2 (Theme)؛ شاشة شبكات مزدوجة وظيفية |
| 16 | التغييرات المقترحة | لا فجوة وظيفية موثّقة (§1-ط) |

---

## 4. FrmLoginHistory — سجل محاولات الدخول

| # | العنصر | الوصف كما هو مبني |
|---|---|---|
| 1 | اسم الشاشة | FrmLoginHistory («آخر 1000 محاولة» — :33) |
| 2 | الوحدة الرئيسية | الأمن والصلاحيات (مفتاح OpenModule `logins` — FrmMain.cs:834) |
| 3 | الغرض | عرض آخر محاولات تسجيل الدخول: متى، من أي مستخدم، من أي جهاز وIP، ونجاح أو فشل (docstring :11-14) |
| 4 | المستخدمون المستهدفون | مسؤولو النظام وأصحاب «Audit.View» |
| 5 | الصلاحيات المطلوبة | حماية فعلية في UserBLL: GetLoginHistory خلف «Audit.View» (:315/:317)؛ الفتح من FrmMain وفق إخفاء غير المصرّح |
| 6 | مصادر البيانات | `UserBLL.GetLoginHistory(userId == 0 ? null : userId, 1000)` (:121) — لا SQL في الواجهة |
| 7 | الإجراءات المتاحة | فلتر مستخدم + زر «عرض» → Reload (:63) |
| 8 | الفلاتر | `_cboUser` (ComboDictionary لمستخدمين، عرض 200/إسقاط 260 :57-62)؛ القيمة 0 = كل المستخدمين |
| 9 | الأعمدة | الوقت AttemptTime، المستخدم Username، النتيجة Success، الجهاز MachineName، IP IpAddress (AddColumn :125-129) |
| 10 | الحالات | عرض قراءة فقط؛ عدد صفوف محدود بـ1000 |
| 11 | رسائل التحقق | لا تحقق إدخال — قراءة فقط؛ نمط معالجة الأخطاء القياسي |
| 12 | الشاشات المرتبطة | FrmUsers (FailedLogins/فتح الحساب يرتبط بالمحاولات الفاشلة)، FrmAuditLog، FrmLogin (مصدر السجلات — SYSTEM.md §5) |
| 13 | التقارير المرتبطة | لا تقارير مخصصة في هذه الشاشة |
| 14 | قواعد العمل | آخر 1000 محاولة فقط (حد استعلام)؛ userId==0 يُترجم null (بدون فلتر) |
| 15 | حالة التنفيذ الحالية | كاملة — 6.2 (Theme.StyleGrid عبر AddColumn) |
| 16 | التغييرات المقترحة | لا فجوة وظيفية موثّقة (§1-ط) |

---

## 5. FrmAuditLog — سجل العمليات (Audit Log)

| # | العنصر | الوصف كما هو مبني |
|---|---|---|
| 1 | اسم الشاشة | FrmAuditLog («سجل العمليات (Audit Log) — آخر 1000 عملية» — :39) |
| 2 | الوحدة الرئيسية | الأمن والصلاحيات (مفتاح OpenModule `audit` — FrmMain.cs:831) |
| 3 | الغرض | تتبّع عمليات النظام (القاعدة 22 — docstring :12): من فعل ماذا، على أي جدول وسجل، وقيم قبل/بعد، مع فلاتر إجراء/جدول/نطاق تاريخ |
| 4 | المستخدمون المستهدفون | مسؤولو النظام وأصحاب «Audit.View» |
| 5 | الصلاحيات المطلوبة | حماية فعلية في AuditBLL: Search خلف «Audit.View» (HR.BLL/Permissions/AuditBLL.cs:40 — الملف 56 سطرًا)؛ الفتح من FrmMain وفق إخفاء غير المصرّح |
| 6 | مصادر البيانات | `AuditBLL.Search(..., 1000)` (:163) — لا SQL في الواجهة |
| 7 | الإجراءات المتاحة | زر «عرض» `_btnRefresh` → Reload (:100-103)؛ Enter في حقلَي الإجراء والجدول → Reload (:104/:114) |
| 8 | الفلاتر | `_txtAction` (:63)، `_txtTable` (:72)، `_dtpFrom` (ShowCheckBox، افتراضي -7 أيام :81-86)، `_dtpTo` (ShowCheckBox، افتراضي اليوم :93-98)؛ القيم الفارغة/غير مُعلَّمة = بلا فلتر (:156-159) |
| 9 | الأعمدة | الوقت ActionTime، المستخدم Username، العملية ActionName، الجدول TableName، السجل RecordId، القيمة القديمة OldValue، القيمة الجديدة NewValue، الجهاز MachineName، IP IpAddress (:167-175) |
| 10 | الحالات | عرض قراءة فقط؛ آخر 1000 عملية (حد استعلام) |
| 11 | رسائل التحقق | لا تحقق إدخال — قراءة فقط؛ نمط معالجة الأخطاء القياسي |
| 12 | الشاشات المرتبطة | جميع شاشات التحرير تكتب فيه (مثال: الإعادة الإدارية لكلمة المرور — نص تأكيد FrmUsers)، FrmLoginHistory، FrmMain |
| 13 | التقارير المرتبطة | لا تقارير مخصصة في هذه الشاشة |
| 14 | قواعد العمل | آخر 1000 عملية فقط؛ التواريخ اختيارية عبر ShowCheckBox (null = بلا حد)؛ الكتابة في السجل تتم من BLL عند العمليات الحساسة لا من الشاشة |
| 15 | حالة التنفيذ الحالية | كاملة — 6.2 (Theme.StyleGrid عبر AddColumn) |
| 16 | التغييرات المقترحة | لا فجوة وظيفية موثّقة (§1-ط) |

---

## 6. FrmChangePassword — تغيير كلمة المرور (بما فيها الوضع الإلزامي S-01)

| # | العنصر | الوصف كما هو مبني |
|---|---|---|
| 1 | اسم الشاشة | FrmChangePassword («تغيير كلمة مرور» / في الوضع الإلزامي: «تغيير إلزامي لكلمة المرور» — :27/:59) |
| 2 | الوحدة الرئيسية | الأمن والصلاحيات — حوار يُفتح من قائمة المستخدم الحالي، ومن تسجيل الدخول إلزاميًا بعد إعادة التعيين (S-01) |
| 3 | الغرض | تغيير كلمة مرور المستخدم الحالي: إخفاء الحروف (UseSystemPasswordChar) + تأكيد؛ وفي الوضع الإلزامي لا يُغلق حتى النجاح (docstring :11-14) |
| 4 | المستخدمون المستهدفون | كل مستخدم مسجَّل الدخول (لا يلزم صلاحية إدارية) |
| 5 | الصلاحيات المطلوبة | `UserBLL.ChangePassword(userId, current, new)` (UserBLL :210) يتحقق من كلمة المرور الحالية (:216) — بوابة ملكية ذاتية لا صلاحية إدارية |
| 6 | مصادر البيانات | `UserBLL.ChangePassword(AppContext.CurrentUser.UserId, _txtCurrent.Text, _txtNew.Text)` (:96) — لا SQL في الواجهة |
| 7 | الإجراءات المتاحة | «حفظ» (AcceptButton :45)؛ زر إلغاء مخفي `new Button { Visible = false }` (:46) — لا إلغاء في الوضع الإلزامي |
| 8 | الحقول | كلمة المرور الحالية (:34)، كلمة المرور الجديدة (:35)، تأكيد كلمة المرور (:36) — الثلاثة AddField مخفية الحروف؛ الوضع الإلزامي يملأ الحقل الحالي مسبقًا (:58) |
| 9 | التغذية الحية | لا شبكة — تحقق فوري عند الحفظ: تطابق الجديد والتأكيد حرفيًا StringComparison.Ordinal (:90) ثم نداء BLL |
| 10 | الحالات | الوضع العادي / الوضع الإلزامي `_mandatory` (:21/:57)؛ FormClosing يمنع الإغلاق إذا `_mandatory && !_succeeded` (:60-62)؛ العنوان يتحول إلى «تغيير إلزامي لكلمة المرور» |
| 11 | رسائل التحقق | عدم تطابق التأكيد (:90)؛ سياسة كلمة المرور داخل UserBLL (ChangePassword :210) — «8 أحرف على الأقل، حروف وأرقام» كما في PromptPassword؛ نمط BusinessException→ShowError |
| 12 | الشاشات المرتبطة | FrmLogin (S-01: فتح إلزامي بعد إعادة التعيين — MustStillChangePassword UserBLL.cs:554)، FrmUsers (إعادة التعيين الإدارية) |
| 13 | التقارير المرتبطة | لا تقارير |
| 14 | قواعد العمل | S-01: بعد إعادة التعيين الإدارية يُفرض تغيير لا يُغلق حتى النجاح؛ التخزين PBKDF2 v2 (PasswordHasher.cs:9-20) مع ترقية تلقائية من v1 بعد أول دخول ناجح (UserBLL.cs:26) |
| 15 | حالة التنفيذ الحالية | كاملة — 6.2 (Theme)؛ الوضع الإلزامي مطبق |
| 16 | التغييرات المقترحة | لا فجوة وظيفية موثّقة (§1-ط) |

---

## ملحق الوثيقة — حدود التغطية

- التغطية: 8 ملفات شاشة بمجموع 1917 سطرًا عبر 6 أقسام (عائلتا دمج تحريرية: FrmUsers+FrmUserEdit وFrmRoles+FrmRoleEdit؛ والأقسام المستقلة FrmPermissions وFrmLoginHistory وFrmAuditLog وFrmChangePassword).
- FrmLogin (132 سطرًا) خارج هذه الوحدة عمدًا: وُثّق سلفًا ضمن SYSTEM.md §5 (إطار التطبيق والدخول).
- بوابات الصلاحيات الموثقة من الكود: UserBLL «Users.Manage» :182/241/248/274/303/310/435/469/520؛ (Users.Manage|Roles.Manage) :296/324/345/360/388/492؛ «Audit.View» :317؛ AuditBLL «Audit.View» :40؛ ChangePassword تحقق ملكية ذاتية :210/:216.
- التشفير: الصيغة الرائجة PBKDF2 v2 («PBKDF2$<iterations>$<hash-hex>» — PasswordHasher.cs:9-20)، v1 القديمة SHA-256+salt تُتحقَّق بشفافية ويرقّى الصف تلقائيًا بعد أول دخول ناجح (UserBLL.cs:26)؛ docstring FrmUsers (SHA-256+salt) قديم — كُتبت الحقيقة الرائجة في هذه الوثيقة.
- لم يُختبر: المظهر البصري وRTL (اختبارات G5 عند المالك)؛ هذه الوثيقة توثيقية من الكود ولا تغيّر أي سلوك.
