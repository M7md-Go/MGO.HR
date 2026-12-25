# ModernTime v2.5.1 — Release Notes (Phase 09 Preparation)

**Status:** Phase 09 preparation complete. No Tag, GitHub Release, or published package was created.

## Included Work

- **PR #6:** PHASE 00 baseline reports and verified project risks.
- **PR #7:** Writable data moved to `%ProgramData%\MGO.HR`, with non-destructive legacy MDB migration and a Windows verification script.
- **PR #8:** PBKDF2-HMAC-SHA256 password hashing, legacy verification, automatic upgrade after login, independent vectors, and CI benchmark.
- **PR #9:** Actual inventory of 63 WinForms screens and UI QA baseline.
- **PR #10:** Access static audit and typed Date parameters for nullable attendance times.
- **PR #11:** `HR.UI` assembly and file version unified to **2.5.1.0**.
- **PR #12:** Documentation, test-evidence, and security reconciliation.
- **PR #13:** Secure first-run admin setup replacing the hardcoded default credential.
- **PR #14:** Clean versioned CI package `ModernTime-2.5.1.zip` without PDB files.

## Verification

- Integrated `master` CI Build and executable tests: **Passed** — [run 51797683742](https://github.com/M7md-Go/MGO.HR/actions/runs/51797683742).
- Phase 09 clean package generation: **Passed** — [run 51799188952](https://github.com/M7md-Go/MGO.HR/actions/runs/51799188952).
- Package: `ModernTime-2.5.1.zip`, 344,951 bytes, 9 files without PDBs.
- SHA-256: `dd3061ae0f6c9afa45f006690fc2e55c96820f230e1a8492705d2923823eda04`.

## Known Limitations / Deferred Tests

- Windows installation, Standard User, second Windows user, NTFS ACL, and visual/responsive tests are **Deferred by user**.
- Real Access/Jet CRUD, transaction, schema-upgrade, backup/restore, and automatic password-upgrade tests are **Deferred by user**.
- Target-hardware PBKDF2 performance benchmark remains required.
- No PostgreSQL support, no Installer/MSI, and no MSTest `HR.Tests` project are included.
- Legacy Logs/Backups are not bulk-migrated or deleted.

## Release Gate

The package is prepared but **not approved for release**. Deferred runtime tests must be addressed, and explicit user authorization is required before creating a Tag or GitHub Release.
