# ModernTime v2.5.1 — Draft Release Notes

**Status:** Draft only. No Tag, GitHub Release, or published package was created.

## Included Work Under Review

- **PR #6:** PHASE 00 baseline reports and verified project risks.
- **PR #7:** Writable data moved from the install folder to `%ProgramData%\MGO.HR`, with non-destructive legacy MDB migration and Windows verification script.
- **PR #8:** PBKDF2-HMAC-SHA256 password hashing, legacy hash verification, automatic upgrade after login, independent test vectors, and CI benchmark.
- **PR #9:** Actual inventory of 63 WinForms screens and UI QA baseline.
- **PR #10:** Access static audit and typed Date parameters for nullable attendance times.
- **This PR:** `HR.UI` assembly and file version unified to **2.5.1.0**.

## Verification

- CI Release x86 builds passed for the reviewed branches.
- PasswordHasher PowerShell tests and independent PBKDF2 vectors passed.
- Static UI inventory and Access schema checks passed.

## Known Limitations / Blocked Tests

- Windows installation, Standard User, second Windows user, NTFS ACL, and visual/responsive tests remain blocked.
- Real Access/Jet CRUD, transaction, schema-upgrade, backup/restore, and automatic password-upgrade tests remain blocked.
- Target-hardware PBKDF2 performance benchmark remains required.
- No PostgreSQL support, no Installer/MSI, and no MSTest `HR.Tests` project are included.
- Legacy Logs/Backups are not bulk-migrated or deleted.

## Release Gate

This draft is not a release approval. Final release requires the Windows acceptance checklists and explicit authorization for Tag/Release creation.
