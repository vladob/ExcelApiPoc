> Workbook preparation during export, confirmation, backups and acceptance tests: [UPGRADE.md](UPGRADE.md).

> For the indexed export performance update and migration behavior, see [PERFORMANCE.md](PERFORMANCE.md). The notes below describe the initial 1.3.1 export.

# Account conclusion export

Based on add-in 1.3.0, commit 67324a2. Assembly/package versions are unchanged.

## Use

1. Create missing account sheets. Newly created sheets have `Zaver` in column A immediately after the assessment categories, and an empty text cell in column D.
2. Existing sheets are preserved. Add `Zaver` in column A below their assessment rows and the conclusion in column D if necessary. `Záver` is also accepted when reading.
3. Save the audit workbook to a local or network folder. Place the legacy workbook in that same folder.
4. From the active audit workbook, click **Export account conclusions**. Select the legacy workbook. Selection outside the source folder is rejected before opening the destination.
5. Review the destination and save it. Save any edits to the source as well.

The target must have an actual Excel table named `AuditAccountConclusions`, with columns `AccountCode`, `Conclusion`, `SourceWorkbook`, `SourceWorksheet`, `SourceCell`, and `SourceLink`. AccountName and other columns are preserved. Account codes are matched as three digits, allowing numeric 13 to match text 013. Missing destination accounts are skipped and listed in the informational completion message; matching accounts are still transferred. No rows are added. Duplicate destination codes stop the export before any writes. Counts of transferred and blank conclusions include matched accounts only.

Every source account must have exactly one conclusion label below its AccountDetail table. Blank conclusions overwrite the matching destination text with blank. Target accounts absent from the source are unchanged. Hyperlinks use the source filename and escaped worksheet/cell reference; keep both workbooks together when moving them. Export copies current cell values; it does not create external formula links or automatically save either workbook.

The button requires an active recognised audit workbook with a file already on disk. It does not require that every subsequent edit has been saved. The saved-workbook and destination checks are repeated on click.

If the destination is not open, it is opened without updating links, with programmatic macros disabled. A destination already open is reused. Read-only and protected destinations are rejected. Formula autofill and events are restored after writing. A COM/write failure may leave partial changes: an error explicitly tells the user to review before saving.

## Windows Excel acceptance checks

- Build ExcelApiPoc.AddIn using the existing .NET Framework 4.8 build procedure.
- New unsaved audit workbook: export disabled. Save: button enables without reopening Excel. Switch to an unrelated workbook: disabled.
- Create a missing account sheet: label follows assessment rows, column D accepts multiline text, print area includes it.
- Existing account sheets and entered assessment texts remain intact.
- Transfer account 013 to target numeric 13 or text 013; verify the correct row and unchanged AccountName.
- Verify long multiline text and text beginning with `=` remain literal text.
- Re-export after editing, and after clearing a conclusion: matching text updates/clears without duplicates.
- Select a file outside the source directory or source itself: rejected without writing.
- Missing table/header, duplicate account, missing/duplicate Zaver label, source Excel error, read-only/protected target: no cell writes.
- Follow a link with spaces/apostrophes in the sheet name, with source open and closed. Move both files to another folder and repeat.
- Save/reopen both files and verify links and the legacy XLOOKUP results. Existing 38 legacy broken formulas are outside this change.

Automated compilation and desktop Excel execution were not available in the Linux editing environment. Static checks do not replace these acceptance checks.

- Missing destination accounts: matching accounts transfer; missing codes are listed as information. Test a mix, no missing accounts, and all accounts missing (zero transfers).
