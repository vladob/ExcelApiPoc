# ExcelApiPoc.AddIn 1.3.2

Prepared 9 December 2026. Assembly/file version: 1.3.2.0.
Windows, 64-bit Microsoft 365 Excel, .NET Framework 4.8.

## Changes since 1.3.1

- Hidden source index AuditAccountConclusionSources on _AccountConclusions, with bulk reads and grouped destination writes.
- Existing account sheets are supported without changing their conclusions. Missing Zaver rows can be inserted after the assessment section.
- Named conclusion cells keep hyperlink targets aligned when rows are inserted. Re-export after source file or sheet renames.
- Correct row-specific index formulas; existing incorrect calculated columns are repaired before export.
- Compatibility checks at the beginning of export. Older workbooks are upgraded only after confirmation, with the count of populated destination comment/link cells that will be replaced.
- All required backup copies are completed before upgrades. Existing source conclusion text/formulas are preserved; destination comments may be replaced as disclosed. Backup paths and upgrade results appear in the completion message.
- Destination preparation discovers account dropdowns below the marker sentence, populates the conclusions table and installs lookup/link formulas in supported layouts. Existing prepared workbooks are recognised without a destructive upgrade.
- Completely empty destination rows are ignored without shifting account mappings. Rows containing content/formulas without an AccountCode are rejected with a row-specific message. New tables avoid placeholder-row creation/deletion.
- Stage timings, excluding file selection and time spent answering upgrade confirmation. Destination opening remains separately measured.
- Missing destination accounts are still skipped; blank source conclusions clear matching destination text. Both workbooks require manual saving.

## Compatibility and scope

No additional API, SQL, converter or Power Query changes relative to a working 1.3.1 installation. Existing server prerequisites still apply. The installer does not modify workbooks. No changes were made to converter logic, fiscal-period behavior or the 38 deferred legacy formula errors in this release.

The revised legacy workbook can still be distributed separately. Older copies can be prepared during export when their account sections match the supported layout. Unknown layouts, protection and ambiguous data require attention rather than guessed modifications. Backups are retained; there is no automatic rollback of a partially failed workbook upgrade.

## Verification

The user confirmed desktop Excel upgrade/export, correct texts and hyperlinks, repeat export with an empty destination row, and correct behavior after saving/reopening. The tested feature head was 01b258975cb6946c3ea11d6fadcc8d423a665360. Screenshots show 79 destination lookup/link pairs and 63 transferred conclusions, with seven unmatched accounts skipped.

Nineteen focused helper tests passed. The exporter/index/upgrade service compiled against .NET Framework 4.8 and Excel interop with no warnings/errors in an isolated compile project. Template inspection identified 79 sections on 16 worksheets and 244 dropdown accounts.

These checks do not replace the final Windows Release package build and installation smoke test. No packed XLL or installer ZIP was built in the Linux preparation environment.

## Build and distribute

Close Excel. From a clean checkout containing this release commit:

```powershell
.\deployment\ExcelApiPoc.AddIn\Build-Package.ps1 -Version 1.3.2
```

Requires Visual Studio/MSBuild, the .NET Framework 4.8 targeting pack and NuGet access. The script restores dependencies, rebuilds Release, validates versions and produces:

`deployment/ExcelApiPoc.AddIn/artifacts/ExcelApiPoc.AddIn-1.3.2-x64.zip`

The package includes the packed x64 XLL, Install.cmd, rollback/uninstall scripts, INSTALL-SK.md, these notes and release.json with source commit and XLL SHA-256. Use this freshly built package, not the previous Debug XLL.

1. Keep the previous installer. Extract the complete new ZIP and run Install.cmd with Excel closed.
2. Verify Settings shows 1.3.2, API settings are retained and connection succeeds.
3. Export two distinct test conclusions to an already prepared same-folder workbook. Check text, links and skipped accounts, then save/reopen and repeat.
4. On disposable older copies, test No (no changes/backups), then Yes (backups, upgrade, export). Check original comments in backups and preserved source assessments/conclusions.
5. Verify the add-in reloads after restarting Excel. Confirm rollback on a test installation.

Detailed workbook tests: docs/account-conclusions/UPGRADE.md in the repository. Slovak auditor instructions: INSTALL-SK.md in this package.
