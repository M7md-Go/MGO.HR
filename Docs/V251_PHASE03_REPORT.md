# V251_PHASE03_REPORT — Phase 03: Password Security Enhancement

## Phase Summary

تم استبدال إنشاء كلمات المرور بـ SHA-256 سريعة بـ PBKDF2-HMAC-SHA256 متوافق مع .NET 4.0، مع:
- صيغة جديدة في `PwdHash`: `PBKDF2-SHA256$Iterations$KeyLength$HashHex`؛ تبقى `Salt` كما هي.
- التحقق من Hashات SHA-256 القديمة ومقارنتها بثابت الزمن.
- ترقية تلقائية بعد تسجيل دخول ناجح؛ فشل كتابة الترقية يُسجل ولا يمنع الدخول.
- رفض المدخلات التالفة والتكرارات الشاذة دون crash أو كشف كلمة مرور.
- قيمة افتراضية `120000` تكرارة قابلة للضبط عبر `Security.Pbkdf2Iterations` في `App.config`.

## Files Changed

- `HR.Helpers/PasswordHasher.cs`
- `HR.BLL/UserBLL.cs`
- `HR.UI/App.config`
- `.github/workflows/build.yml`
- `Scripts/Test-PasswordHasher.ps1` (جديد)
- `Scripts/Benchmark-PasswordHasher.ps1` (جديد)
- `Docs/V251_PHASE03_REPORT.md`

## Problems Fixed

- **R-01:** استخدام SHA-256 بملح كدالةhash سريعة لكلمات المرور.
- عدم وجود ترقية تدريجية للـ Hashات القديمة.
- malformed hash/salt/iteration input could previously cause exceptions instead of a safe verification failure.

## Tests Executed

| الفحص | الحالة | الدليل |
|---|---|---|
| CI Build Release x86 | Passed | [run 51780824421](https://github.com/M7md-Go/MGO.HR/actions/runs/51780824421) |
| PowerShell PasswordHasher tests | Passed | Same CI run: `PasswordHasher tests passed.` |
| Independent PBKDF2 vectors generated with Python | Passed | Iteration 1 and iteration 1000 vectors in CI |
| Legacy SHA-256 verification and wrong-password rejection | Passed | CI test step |
| Corrupt hash/salt/iteration rejection | Passed | CI test step |
| Local Windows PowerShell execution | Not Tested | No Windows/PowerShell in sandbox |
| Automatic upgrade inside a real Access database | Blocked | Requires Windows + Jet + test database |

## Benchmark — CI Windows

أظهر قياسان على CI تباينًا في الأداء؛ القيم هي متوسط milliseconds على 3 runs:

| Iterations | Run 51780634789 | Run 51780824421 |
|---|---:|---:|
| 50,000 | 110 ms | 186 ms |
| 100,000 | 224 ms | 352 ms |
| **120,000 (default)** | **251 ms** | **422 ms** |
| 200,000 | 426 ms | 690 ms |

The default `120000` was selected from measured results as a balanced login cost, not randomly. A benchmark on target customer hardware is still required.

## Remaining Issues

1. Automatic hash upgrade inside a real Access database has not been executed; it remains **Blocked**.
2. `HR.Tests`/MSTest was not created because MSTest V2 does not support .NET 4.0; PowerShell tests are the executable fallback.
3. CI benchmark variability means target-device performance must be measured before release.
4. No production passwords or customer database were used.

## Regression Risks

- New hash strings remain below the `PwdHash VARCHAR(120)` limit (approximately 89 characters maximum).
- Legacy hashes remain readable until their owner logs in successfully.
- A failed upgrade write is logged and does not block an otherwise valid login.
- PBKDF2 is implemented manually because .NET 4.0 lacks the modern HMAC-SHA256 constructor; independent standard vectors now guard correctness.

## Approval Gate

Code, build, executable PowerShell tests, independent vectors, and benchmark: **Passed**.
Real Access login/upgrade and target-hardware performance: **Blocked / Not Tested**.
Phase 03 جاهزة للمراجعة، لكنها غير معتمدة للإصدار قبل تنفيذ تلك اختبارات Windows.
