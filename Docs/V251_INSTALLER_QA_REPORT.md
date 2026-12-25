# V251_INSTALLER_QA_REPORT — Phase 07: Installer & Deployment QA

## Phase Summary

- Unified `HR.UI` version to **2.5.1.0** in `AssemblyVersion` and `AssemblyFileVersion`.
- `FrmAbout` reads the assembly version and will display **2.5.1**.
- Other class-library assemblies remain unchanged because the approved scope is **HR.UI only**.
- No `Installer/ModernTimeSetup.iss`, MSI, or `app.manifest` exists in the repository.
- No Tag or GitHub Release was created.

## Files Changed

- `HR.UI/Properties/AssemblyInfo.cs`
- `Docs/V251_INSTALLER_QA_REPORT.md` (جديد)
- `Docs/V251_RELEASE_NOTES.md` (مسودة جديدة)

## Tests Executed / Results

| الفحص | الحالة |
|---|---|
| Version consistency in HR.UI AssemblyInfo | Passed — 2.5.1.0 |
| CI Build Release x86 | Passed — [run 51782036627](https://github.com/M7md-Go/MGO.HR/actions/runs/51782036627) |
| Clean install as Administrator | Blocked — no installer and no Windows runtime |
| Upgrade over previous version with client data preserved | Blocked |
| Uninstall/reinstall and backup preservation | Blocked |
| .NET Framework prerequisite check | Blocked — target remains .NET 4.0 Client, not 4.8 |
| Access Jet 32-bit provider check | Blocked |
| PostgreSQL server availability | Not applicable — no PostgreSQL support or bundled server |

## Remaining Issues

1. Installer creation is a separate architectural decision; this phase did not create an MSI or `.iss` file.
2. Clean install, upgrade, uninstall, and data-preservation tests require Windows and a test package.
3. CI artifact remains named `ModernTime.zip`; release tagging/naming was not changed.

## Approval Gate

HR.UI version unification is ready for review. Installer/deployment QA is **Blocked** and not approved for release until a Windows installation package and runtime tests are available.
