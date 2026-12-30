# ExcelApiPoc.AddIn 1.3.0

Assembly/file version: 1.3.0.0. Target: Windows, 64-bit Microsoft 365 Excel, .NET Framework 4.8.

## Changes

- Explicit accounting-period start/end dates, retained for workbook recalculation.
- Calendar-year operation remains the default. FiscalYear identifies the year in which the period ends.
- When the requested period has no filing, an eligible prior filing may identify the calculation template; historical figures never become current-period official comparison values. Evidence is retained in Calculation Basis.
- Fixed the SQL bigint template-ID reader and expected missing-name COM exceptions during analytical validation setup.
- Distinct installer version, matching release notes, and Slovak installation instructions included in both package paths.

## Server requirements

Deploy the matching API from this branch and ensure migration
Database/AuditAddIn/Migrations/NonCalendarFiscalPeriod/010_CreatePeriodCandidateFunction.sql
has been applied to AuditAddIn. Restart the IIS application pool after deploying the API.
The XLL installer does not deploy SQL or API changes.

## Build on Windows

From a clean checkout after pulling this commit:

```powershell
.\deployment\ExcelApiPoc.AddIn\Build-Package.ps1 -Version 1.3.0
```

Requires Visual Studio/MSBuild, the .NET Framework 4.8 targeting pack and NuGet access.
Output: deployment/ExcelApiPoc.AddIn/artifacts/ExcelApiPoc.AddIn-1.3.0-x64.zip.
The ZIP contains release.json with the source commit and packed XLL SHA-256.
Use Build-Package.ps1 for the release; do not reuse an old Debug XLL.

## Acceptance before distribution

Test the actual ZIP on Windows: install/update from 1.2.0, verify Settings shows 1.3.0,
check the API connection, create a calendar-year workbook and a custom-period workbook,
save/reopen and recalculate both, and verify rollback. Keep the prior installer.
The release-preparation environment cannot execute Excel or the Windows installer;
these acceptance checks remain required.

## Known limitations

- SIMOP source reconciliation differences and unresolved analytical mappings remain review items; report creation is not validation of the source accounts.
- GL Comparison leaves closing comparisons blank without AJ opening records. Use Account Summary for closing differences incorporating GL opening balances.
- Current-period official comparisons remain unavailable when only prior template evidence exists.
- RegisterUZ lookup requires whole-month period boundaries.
- ConvertToIfoSoft_v3.xlsm is distributed separately. Its replacement VBA module and instructions are under tools/ConvertToIfoSoft_v3; existing Power Query formulas need no changes.
