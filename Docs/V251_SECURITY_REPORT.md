# V251_SECURITY_REPORT — Phase 08 Security Reconciliation

## Implemented Security Changes Under Review

- **PR #8:** PBKDF2-HMAC-SHA256 with per-user random salt, constant-time comparison, legacy SHA-256 verification, automatic upgrade after successful login, malformed-input rejection, and independent test vectors.
- **PR #7:** Writable data moved to `%ProgramData%\MGO.HR`; NTFS rules are applied only to newly created default folders; legacy MDB migration is non-destructive; Windows ACL/write verification script is included.

## Unresolved Findings

| ID | Severity | Finding | Evidence / Required Action |
|---|---|---|---|
| S-01 | **P1** | Default bootstrap admin credentials are hardcoded as `admin / Admin@123`, and no enforced first-login change was found. | `HR.BLL/UserBLL.cs` (`DefaultAdminPassword`, `InitializeFirstAdmin`). Requires an approved secure bootstrap design; not changed in this phase. |
| S-02 | **P2** | Demo users use a known password `Demo@123`. | `HR.BLL/DemoDataBLL.cs` (`DemoPassword`). Restrict demo data to controlled test environments and document/disable it for production. |
| S-03 | **P2 architecture** | SQL/OleDb exists outside DAL in `EmployeeBLL`, `DemoDataBLL`, and `BackupBLL`. | Contradicts the old PHASE13 claim; requires a separate layered-refactor proposal. |
| S-04 | **P2 performance** | PBKDF2 default `120000` was benchmarked on CI, not target hardware. | CI average ranged approximately 251–422 ms across two runs; benchmark target devices before release. |
| S-05 | **P2 deployment** | Shared `BuiltinUsers` modify rights on Database/Backups are required by the current shared-Access design but broaden access to all Windows users. | Review with customer security policy; custom `DataFolder` and NTFS ACLs remain the supported isolation mechanism. |

## Positive Controls Verified

- No plaintext password storage was added; passwords are hashed.
- No password or secret is written to logs by the new code.
- Legacy password hashes remain verifiable and upgrade only after successful authentication.
- Corrupt hash/salt/iteration inputs return verification failure without crashing.
- No DPAPI, license file, or `DatabaseSetup.xml` exists to reconcile.

## Approval Gate

Implemented controls are **Passed** as documented, but **S-01 is an unresolved P1**. This report does not approve release until the default-admin bootstrap issue receives an explicit security decision and the Windows runtime tests are completed.
