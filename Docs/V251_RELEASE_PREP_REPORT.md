# V251_RELEASE_PREP_REPORT — Phase 09: Final Release Preparation

## Phase Summary

- Reviewed PR #14 on `master` after PRs #6–#13; this report is historical evidence for that branch.
- Final integrated CI Build and executable tests: **Passed**.
- Prepared a clean versioned release package through CI: **`ModernTime-2.5.1.zip`** (PR #14 historical artifact).
- No Tag, GitHub Release, or published package was created.
- Windows/Access/Installer runtime tests remain **Deferred by user**.

## Files Changed

- `.github/workflows/build.yml` — excludes PDB files and generates a versioned package name from `ModernTime.exe`.
- `Docs/V251_RELEASE_NOTES.md` — updated preparation status and package evidence.
- `Docs/V251_RELEASE_PREP_REPORT.md` (جديد).

## Final Build and Tests

| الفحص | الحالة | الدليل |
|---|---|---|
| Integrated `master` CI Build | Passed | [run 51797683742](https://github.com/M7md-Go/MGO.HR/actions/runs/51797683742) |
| First-run setup static checks | Passed | Same run |
| PasswordHasher tests and independent vectors | Passed | Same run |
| Phase 09 CI Build and clean package generation | Passed | [run 51799188952](https://github.com/M7md-Go/MGO.HR/actions/runs/51799188952) |
| Windows/Access/Installer runtime tests | Deferred | Postponed by user |

## Release Package (PR #14 historical evidence)

- **File:** `ModernTime-2.5.1.zip`
- **CI artifact:** `ModernTime-win-x86` from [run 51799188952](https://github.com/M7md-Go/MGO.HR/actions/runs/51799188952)
- **Size:** 344,951 bytes
- **SHA-256:** `dd3061ae0f6c9afa45f006690fc2e55c96820f230e1a8492705d2923823eda04`
- **Contents:** 9 files in that historical run — `ModernTime.exe`, `ModernTime.exe.config`, five HR class-library DLLs, `Interop.ADOX.dll`, and `Database/ModernTime_Schema.sql`. The integrated workflow also retains `Database/PostgreSQL_Schema.sql`, so a new package and hash are required.
- PDB files and suspicious credential/key entries: **not present**.

## Version and Safety Checks

- `HR.UI` AssemblyVersion and AssemblyFileVersion: **2.5.1.0**.
- No hardcoded default-admin credential or `InitializeFirstAdmin` remains in C#.
- `DataFolder` and `Security.Pbkdf2Iterations` settings are present.
- The integrated target branch contains PostgreSQL support, `Installer/ModernTimeSetup.iss`, and `HR.Tests`; runtime validation for those components remains deferred.

## Regression Risks

- The package hash applies to CI run 51799188952; any later code change requires a new build and hash.
- Runtime validation on Windows, Access, and Installer remains deferred and is not claimed as passed.

## Approval Gate

PR #14 Phase 09 preparation and clean package generation: **Passed historically**. Integrated-branch CI: **pending**.
Release approval: **Not granted**. A Tag or GitHub Release requires explicit user authorization after the deferred runtime tests are addressed.
