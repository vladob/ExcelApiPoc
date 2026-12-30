# ConvertToIfoSoft v3: reviewed workbook VBA update

Source: user-tested ConvertToIfoSoft_v3.xlsm supplied on 3 December 2026.
No client workbook, client paths or source data are committed here.

## Findings

The workbook contains the nine conversion queries plus the two optional export-preview queries.
SIMOP writes UTF-8; Gelnica retains Windows-1250. Saved settings use FiscalYear 2026
and 2025-10-01 through 2026-09-30. The saved ConversionSettings query is a neutral
Gelnica placeholder; ExportUsingSavedSettings replaces it with literal settings before refresh.
The empty ConversionPackage and report tables are not proof of a failed export: refresh is required.

The old setup prompt/defaults still used the period start-year. This module corrects
that prompt, uses October of FiscalYear-1 through September of FiscalYear for a new
SIMOP setup, validates the end-year in both setup and saved-settings export, and
makes the encoding-error message reflect the actual charset. Existing saved dates
are retained for review. Conversion and reconciliation logic is unchanged.

## Apply to your working workbook (Excel on Windows)

1. Save a backup copy of the .xlsm.
2. Press Alt+F11. In Project Explorer select the IfoSoftWorkflow standard module.
3. Export that module as a backup, then remove it from this workbook project.
4. File > Import File: import IfoSoftWorkflow.bas from this folder. It uses Windows-1250/CRLF for the VBA editor.
5. Debug > Compile VBAProject; save as .xlsm. Do not reinstall the Power Query queries.
6. ExportUsingSavedSettings: use a fresh OutputFolder. Check SIMOP produces six files and the same totals/differences as before.
7. In a separate copy test SetupAndExportIfoSoft: fiscal year 2026, 2025-10-01 to 2026-09-30; test that a mismatched end-year stops export.
8. Recheck a Gelnica calendar-year sample before distributing a clean converter master.

This review extracted the VBA and M definitions without executing Excel, Power Query or macros.
The supplied workbook was not rewritten. Stored queries were checked against the earlier
conversion definitions; source configuration differs intentionally from the settings worksheet
until the export macro applies it. Retain the working workbook as the base.
