# ExcelApiPoc.AddIn 1.3.1

Assembly/file version: 1.3.1.0. Windows, 64-bit Microsoft 365 Excel, .NET Framework 4.8.

## Changes since 1.3.0

- Newly created account detail sheets include a Zaver row after the four assessment categories, with conclusion text in column D.
- Export account conclusions transfers current conclusion values and relative source-cell hyperlinks into an existing AuditAccountConclusions table.
- Export requires a saved source audit workbook and a destination in the same folder.
- Missing destination accounts are skipped and listed in the informational completion message. No rows are added. Transfer and blank counts cover matching accounts only.
- Blank source conclusions clear matching destination text. Accounts absent from the source remain unchanged.
- Fixed dynamic null binding when reading blank label cells.
- Existing account sheets remain intact and need a Zaver row added manually when absent.
- Destination remains open for review and manual saving. Duplicate accounts, missing columns and protected/read-only targets are rejected.

## Compatibility

No additional API, SQL, converter or Power Query changes relative to a working 1.3.0 installation. Existing 1.3.0 server prerequisites and limitations still apply; see RELEASE-1.3.0.md in the repository. The legacy workbook with AuditAccountConclusions and dynamic arrow hyperlinks is distributed separately, not installed or overwritten by this package.

## Verification

On 8 December 2026 the user confirmed desktop Excel export and working hyperlinks in the revised legacy workbook. The reported export transferred 63 conclusions (28 blank), skipping accounts 355, 357, 558, 662, 701, 771 and 799. The workbook opened normally.

These checks covered the feature build before the 1.3.1 version bump. The final 1.3.1 Release package still requires a Windows build, installation test and export/link smoke test. No binary was built in the Linux release-preparation environment.

## Build the installation package

Close Excel. From a clean checkout of this release-preparation commit, run in Windows PowerShell:

```powershell
.\deployment\ExcelApiPoc.AddIn\Build-Package.ps1 -Version 1.3.1
```

Requires Visual Studio/MSBuild, the .NET Framework 4.8 targeting pack and NuGet access. The script restores dependencies, rebuilds Release, validates the built version, packs the x64 XLL and creates:

`deployment/ExcelApiPoc.AddIn/artifacts/ExcelApiPoc.AddIn-1.3.1-x64.zip`

The ZIP includes Install.cmd, rollback/uninstall scripts, INSTALL-SK.md, these release notes and release.json with the source commit and packed-XLL SHA-256. Do not reuse the previous Debug XLL.

## Before distributing

1. Keep the 1.3.0 installer for rollback. Extract the entire 1.3.1 ZIP and run Install.cmd with Excel closed.
2. Start Excel; verify Settings reports 1.3.1 and saved API settings are retained.
3. Export conclusions from a saved audit workbook into a same-folder legacy workbook. Verify skipped-account information, blank clearing, matching text and source links.
4. Save/reopen both workbooks and check a link with the source closed. Verify the unsaved-workbook button restriction and rejection of an outside-folder destination.
5. Check Excel reloads the add-in after restarting, and verify rollback on a test installation.

The 38 deferred broken legacy workbook formulas are outside this release.
