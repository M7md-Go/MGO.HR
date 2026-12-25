# V251_PHASE01_REPORT — Phase 01: Windows Data Directories & Permissions

## Phase Summary

تم تنفيذ تعديل فعلي لنقل مجلدات البيانات القابلة للكتابة من مجلد Program Files الافتراضي إلى `%ProgramData%\MGO.HR`، مع:
- الإبقاء على تجاوز `DataFolder` عبر `HR.UI/App.config` للمسارات المخصصة أو الشبكة.
- بقاء `SchemaPath` والـ `DatabasePath` النسبي المصرح به مربوطين بـ `ContentFolder` للتوافق مع الإصدار السابق.
- إنشاء `Database`, `Logs`, `Backups`, `Photos`, `Attachments`, `Archive`, `EmployeeFiles` عند غيابها.
- ضبط NTFS للمجلدات الجديدة في المسار الافتراضي فقط؛ لا تُعدّل صلاحيات المسارات المخصصة.
- ترحيل `Database\ModernTime.mdb` القديم بصورة غير تدميرية عبر نسخة مؤقتة بقفل حصري والتحقق من الحجم؛ الأصل لا يُحذف.
- بديل قراءة للصور والمرفقات النسبية القديمة من مجلد البرنامج.
- رسائل عربية صريحة لرفض الكتابة في التهيئة والنسخ والأرشيف وإضافة المرفقات والصور.

## Files Changed

- `HR.Helpers/AppContext.cs`
- `HR.Helpers/DataFolderManager.cs` (جديد)
- `HR.BLL/BootstrapBLL.cs`
- `HR.BLL/BackupBLL.cs`
- `HR.BLL/ArchiveBLL.cs`
- `HR.BLL/EmployeeFileBLL.cs`
- `HR.BLL/DemoDataBLL.cs`
- `HR.UI/UI/FrmEmployeeEdit.cs`
- `HR.UI/UI/FrmEmployeeFiles.cs`
- `HR.UI/App.config`
- `Docs/V251_PHASE01_REPORT.md`

## Problems Fixed

- **R-02:** الكتابة الافتراضية داخل مجلد التثبيت لم تعد هي المسار الافتراضي.
- **R-08:** خاصية `LogsFolder` لم تعد تنشئ المجلد كجانب أثر عند القراءة.
- الصور والمرفقات الجديدة لم تعد تُكتب افتراضيًا داخل `BaseDirectory`.
- `DefaultBackupFolder` لم يعد ينشئ مجلدًا عند مجرد الاستعلام؛ الإنشاء عند كتابة نسخة مع معالجة فشل واضحة.
- أخطاء `UnauthorizedAccessException` في المسارات المستهدفة لم تعد تُخفى خلف رسالة عامة فقط.

## Tests Executed

| الفحص | الحالة | الدليل |
|---|---|---|
| `git diff --check` | Passed | لا أخطاء whitespace |
| CI Build Release x86 على Windows | Passed | [run 51763157893](https://github.com/M7md-Go/MGO.HR/actions/runs/51763157893) |
| Build محلي | Not Tested | لا توجد أدوات MSBuild/.NET في بيئة sandbox |

## Test Results — Windows / Jet / NTFS

| الاختبار المطلوب | الحالة | السبب |
|---|---|---|
| تثبيت نظيف بحساب Administrator | Blocked | يحتاج Windows وInstaller فعلي؛ لا Installer في السورس |
| تشغيل بحساب Standard User | Blocked | يحتاج Windows وNTFS فعلي |
| تسجيل خروج ودخول بحساب Windows آخر | Blocked | يحتاج حسابين Windows |
| إنشاء قاعدة Access جديدة | Blocked | يحتاج محرك Jet OLEDB 4.0 وADOX على Windows |
| حفظ الإعدادات وإنشاء Log | Blocked | يحتاج تشغيل التطبيق وقاعدة Access |
| تنفيذ Backup | Blocked | يحتاج Jet وكتابة فعليّة |
| التحقق من صلاحيات NTFS | Blocked | يحتاج فحص ACL فعلي على Windows |
| ترحيل MDB قديم بدون فقد بيانات | Blocked | لم تستخدم بيانات إنتاج أو نسخة عميل حقيقية |
| اختبارات MSTest آلية | Not Tested | `HR.Tests` لم ينشأ بعد؛ MSTest V2 لا يدعم .NET 4.0 ويحتاج قرار إطار اختبار مستقل |

## Remaining Issues

1. **شرط حرج:** اختبارات Windows وJet وNTFS لم تنفّذ؛ Build وحده لا يثبت سلامة الترحيل أو الصلاحيات.
2. ملفات `Logs` و`Backups` القديمة تبقى في مجلد الإصدار السابق ولا تُحذف؛ لم تُنسخ آليًا لتجنب نسخ كميات كبيرة غير مبررة. للصور والمرفقات النسبية بديل قراءة.
3. لم يتم إنشاء `HR.Tests` في هذه Phase؛ إنشاءه يتطلب حسم إطار MSTest المتوافق مع بيئة .NET 4.0.
4. لا توجد اختبارات على بيانات العملاء الحقيقية؛ لم تُستخدم أي بيانات إنتاج.

## Regression Risks

- تغيير المسار الافتراضي للقاعدة يؤثر على كل نقاط DAL؛ الترحيل غير التدميري وقلّ ملف الأصل يقللان الخطر لكنهما يحتاجان اختبارًا فعليًا.
- المسارات النسبية المصرح بها تبقى نسبة إلى `ContentFolder` عن قصد للتوافق؛ لا تغيير في هذا السلوك.
- صلاحيات NTFS تُطبّق فقط على المجلدات الجديدة في المسار الافتراضي؛ المسارات المخصصة تبقى مسؤولية العميل.
- قراءة الصور/Mرفقات القديمة عبر البديل تبقي الاعتماد على مجلد البرنامج للقراءة فقط، لا للكتابة.

## Approval Gate

**غير جاهزة للانتقال إلى Phase 03 أو للإصدار** قبل تنفيذ اختبارات Windows/Standard User/ثاني مستخدِم/إنشاء MDB/Backup/الترحيل الفعلية. Phase 01 كودًا وبناءً فقط، مع Blocked موثق أعلاه.

## Windows Acceptance Checklist

1. تثبيت نظيف بحساب Administrator ثم تشغيل بحساب Standard User.
2. التأكد من إنشاء `%ProgramData%\MGO.HR` ومجلداتها دون كتابة جديدة في Program Files.
3. تسجيل خروج ثم دخول بحساب Windows ثانٍ وفتح القاعدة وحفظ الإعدادات وكتابة Log.
4. إنشاء قاعدة Access جديدة والتحقق من `ModernTime.mdb` و`.ldb` وصلاحياتهما.
5. تنفيذ Backup والتحقق من الملف في `Backups` وسجل `BackupLogs`.
6. على نسخة اختبارية فقط: وجود MDB قديم بجانب البرنامج وتأكد ترحيله إلى المسار الجديد مع بقاء الأصل وفتح البيانات.
7. فحص `icacls` للمجلدات والتأكد أن المجلد الجذري لا يمنح Users صلاحية Modify وأن Database/Backups لها الصلاحية المبررة.
8. رفض الكتابة عمدًا والتحقق من الرسالة العربية دون crash أو كشف كلمة مرور/تفاصيل حساسة.

## Verification Script

الملف: `Scripts/Verify-DataDirectories.ps1`.

- افحص ACL بدون `-WriteTest` بعد تشغيل التطبيق مرة:
  `powershell.exe -File Scripts\Verify-DataDirectories.ps1`
- لاختبار الكتابة أيضًا، أغلق ModernTime ثم:
  `powershell.exe -File Scripts\Verify-DataDirectories.ps1 -WriteTest`
- اختبار Jet يحتاج PowerShell 32-بت:
  `C:\Windows\SysWOW64\WindowsPowerShell\v1.0\powershell.exe -File Scripts\Verify-DataDirectories.ps1`
- رموز الخروج: `0` نجاح كامل، `1` فشل، `2` توجد اختبارات Blocked.
- السكربت لا يغيّر ACL ولا يحذف بيانات الإنتاج؛ عند `-WriteTest` قد تبقى ملفات مؤقتة إذا كانت إزالتها تحتاج Administrator، ويظهر مسارها صراحةً.
