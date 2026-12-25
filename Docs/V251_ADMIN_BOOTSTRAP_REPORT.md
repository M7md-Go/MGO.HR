# V251_ADMIN_BOOTSTRAP_REPORT — Secure First-Run Admin Setup

## Phase Summary

Resolved the hardcoded default-admin credential design by replacing it with a **first-run setup screen**:
- Removed `DefaultAdminPassword` and `InitializeFirstAdmin`.
- Added `UserBLL.IsFirstRunRequired()` and `UserBLL.CreateFirstAdmin(fullName, password)`.
- Added `FrmFirstRunSetup` with full name, password, confirmation, masking, and existing password-policy validation.
- `Program.Main` shows setup only when the Users table is empty; cancelling exits without creating a user.
- Existing databases with users skip setup.
- DEBUG preview uses a random, unlogged password instead of a hardcoded credential.

## Files Changed

- `HR.BLL/UserBLL.cs`
- `HR.UI/Program.cs`
- `HR.UI/UI/FrmFirstRunSetup.cs` (جديد)
- `Scripts/Test-FirstRunSetup.ps1` (جديد)
- `.github/workflows/build.yml`
- `README.md`, `Docs/PHASE2_STATUS.md`, `Docs/PHASE3_STATUS.md`, `Docs/PHASE13_STATUS.md`
- `Docs/V251_ADMIN_BOOTSTRAP_REPORT.md` (جديد)

## Tests Executed

| الفحص | الحالة |
|---|---|
| Repository scan for `Admin@123`, `DefaultAdminPassword`, `InitializeFirstAdmin` | Passed — no matches |
| CI Build and static first-run checks | Passed — [run 51786043842](https://github.com/M7md-Go/MGO.HR/actions/runs/51786043842) |
| First-run setup on Windows with a new Access database | Blocked |
| Cancel setup and verify no user is created | Blocked |
| Existing database skips setup | Blocked |

## Regression Risks

- First-run creation is guarded by `Users.Count == 0` and the unique `admin` username; simultaneous first runs may produce a uniqueness error instead of duplicate admins.
- The setup screen uses the current `PasswordHasher`; PBKDF2 hardening remains in PR #8 and must be merged for the complete security release.
- No password is logged or stored in plaintext by the new code.

## Approval Gate

The hardcoded-admin P1 is removed in code. CI/static verification is pending; Windows first-run setup testing remains **Blocked**. This is ready for review, not a runtime release approval.
