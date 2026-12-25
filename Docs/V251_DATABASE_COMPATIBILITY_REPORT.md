# V251_DATABASE_COMPATIBILITY_REPORT — Phase 06: Access Integration & Static Audit

## Phase Summary

تم تدقيق Access/DAL استاتيكيًا واصلاح خلل نوعي محدد في معالجات NULL للتواريخ. النطاق الفعلي هو **Microsoft Access Jet 4.0 فقط**؛ لا يوجد PostgreSQL/Npgsql أو `PostgreSqlSqlTranslator` في السورس، وإضافة الدعم خارج نطاق v2.5.1.

## Files Changed

- `HR.DAL/AttendanceAdjustmentDAL.cs`
- `Docs/V251_DATABASE_COMPATIBILITY_REPORT.md` (جديد)

## Static Facts — Passed

- `Database/ModernTime_Schema.sql`: **42** tables, **42** primary-key lines, **35** foreign-key lines, **45** index/unique lines.
- No SQL `SELECT/INSERT/UPDATE/DELETE` found in `HR.UI`.
- `Db` provides typed parameters for null IDs, dates, booleans, single, and currency, plus transaction commit/rollback helpers.
- Schema uses Access DDL (`AUTOINCREMENT`, `YESNO`, `LONG`, `LONGCHAR`, `Now()`, `TOP`).

## Problems Fixed

- **F-01 / P2:** `AttendanceAdjustmentDAL.ApplyToAttendance` passed nullable `StartTime`/`EndTime` as untyped `Db.P(null)` (`VarChar`) while non-null values used `Db.PDate`. Changed all four update/insert parameters to `Db.PDate(startTime/endTime)` so NULL uses `OleDbType.Date` with `DBNull.Value`.

## Problems Documented — Not Changed Here

- **F-02 / P2 architecture:** SQL exists in `HR.BLL/EmployeeBLL.cs` and `HR.BLL/DemoDataBLL.cs`; direct OleDb usage exists in `HR.BLL/BackupBLL.cs` and `HR.BLL/DemoDataBLL.cs`. This contradicts `Docs/PHASE13_STATUS.md` claim of zero direct OleDb outside DAL. A separate layered-refactor proposal is required; no broad rewrite was made.
- **F-03 / P2 test need:** open-ended long leaves are normalized to `2099-12-31` in `LongLeaveDAL` and `LongLeaveBLL`. This is intentional design, but boundary tests are required.
- **F-04 / P3 documentation:** README says 36 tables while the actual schema has 42; `HR.Reports` is mentioned but absent.

## Tests Executed

| الفحص | الحالة | الدليل |
|---|---|---|
| Static SQL/UI and schema checks | Passed | Commands and counts above |
| CI Build Release x86 | Passed | [run 51781712838](https://github.com/M7md-Go/MGO.HR/actions/runs/51781712838) |
| Local Access/Jet execution | Not Tested | No Windows/Jet in sandbox |

## Test Results — Access Runtime Scenarios

| السيناريو | الحالة |
|---|---|
| إنشاء قاعدة Access جديدة والاتصال بها | Blocked |
| Insert/update/delete/retrieve employee | Blocked |
| Search/filter and null/date handling | Blocked |
| Transaction commit and rollback | Blocked |
| Old schema upgrade | Blocked |
| Foreign keys and indexes | Blocked |
| Backup and restore | Blocked |
| Employees/departments/shifts/attendance/leaves/missions/penalties/overtime/reports scenarios | Blocked |

## Regression Risks

- `Db.PDate(null)` now explicitly produces a Date parameter with `DBNull.Value`; this is the intended Jet DATETIME behavior but must be verified against a real Access database.
- No business rules, schema, permissions, or PostgreSQL behavior were changed.

## Approval Gate

Static audit and the nullable-Date fix: **Passed** with CI build. Access runtime compatibility: **Blocked**. Phase 06 is not approved for release until the runtime scenarios are executed on Windows.
