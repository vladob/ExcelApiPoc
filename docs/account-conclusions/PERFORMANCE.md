# Indexed conclusion export

Released as part of 1.3.2. See deployment/ExcelApiPoc.AddIn/RELEASE-1.3.2.md for packaging and validation status.

## Source index and compatibility

`Create missing account sheets` rebuilds `AuditAccountConclusionSources` on the very-hidden `_AccountConclusions` worksheet. It includes existing account sheets, and does not change any existing conclusion value or formula. If an older sheet has no Zaver/Záver label, a blank row is inserted immediately after `Správnosť určenia obdobia`; other content shifts rather than being overwritten. Ambiguous labels or protected sheets stop index preparation.

Export offers a backed-up workbook upgrade when the index is absent; it proceeds only after approval. See [UPGRADE.md](UPGRADE.md). Subsequent exports read it in bulk. After manually adding, deleting or restructuring account sheets, run Create missing account sheets to rebuild it. A deleted/broken named reference stops export before destination writes. The reserved index worksheet is identified by a version marker; unrelated content is not overwritten.

Each conclusion cell in column D receives a worksheet-scoped `_AuditConclusion` name. A unique workbook-scoped `_AuditConclusion_013` (etc.) points to the same cell for the index formulas. Excel adjusts these references when rows are inserted. The visible Zaver label in column A is not the link destination.

The index contains AccountCode (text), Conclusion (blank-safe reference formula), SourceWorksheet (CELL filename formula) and SourceCell (local name). Before export, the actual worksheet name is resolved from the live named range, so sheet renames do not depend on cached CELL results. Both names are checked for consistency. SourceCell exported to the legacy table is now `_AuditConclusion` instead of D16. Existing dynamic arrow formulas continue to combine workbook, sheet and SourceCell and require no template changes.

Save the source after the initial index/name creation. Row insertions within the source keep named links valid. Rename a source file or sheet, then export again to update the destination's stored filename/sheet name. Moving both workbooks together remains supported. Conclusions are copied as values; later edits still require another export.

## Export work and timings

- File selection precedes processing; user selection time is excluded.
- Prepare/repair index (one-time migration plus formula validation).
- Calculate source dependencies (dirty calculation across open workbooks, for correctness even in manual mode).
- Calculate/read source (one index range read plus named-reference validation).
- Open destination (zero file-open work when already open).
- Find/validate/match destination (ZaveryUctov first, fallback if renamed; one account-code range read).
- Write values (four columns, grouped contiguous matched rows; unrelated rows/formulas preserved).
- Update hyperlinks (native links retained, one per matched account).
- Calculate destination dependencies (one dirty pass across open workbooks).
- Restore Excel settings (includes any recalculation triggered by returning to automatic mode).

Timings appear in the completion message and in errors. Screen updating, events, formula autofill and calculation mode are restored through disposal/finally. No claim about measured speed is made until tested in desktop Excel. Recalculation can include other open workbooks; compare with the same workbooks open and the same original calculation mode.

Missing destination accounts are still skipped and listed. Blank conclusions still clear matched text. No destination rows are added and neither workbook is automatically saved. A write failure may leave partial destination changes; the error says so.

## Tests on Windows

1. Keep test copies. Run Create missing account sheets on an existing audit workbook. Verify it reports zero newly created account sheets while preparing the hidden index, and compare all existing conclusion values/formulas before and after.
2. Test an older account sheet without a Zaver row: its four assessment texts and other data survive; a new blank conclusion row follows the fourth assessment. Run again: no duplicate row/name/table.
3. Export twice to an already-open destination; record the timing messages. Only the first export of an unindexed workbook should build the index.
4. Repeat with destination closed. Compare Open destination separately from writes and recalculation.
5. Edit a conclusion, clear another, and export. Check counts, matching values, leading-zero codes and skipped accounts. Unmatched destination rows and formulas must remain unchanged.
6. Insert rows above a named conclusion, save source, and follow both native and arrow links without re-exporting. They should reach the moved conclusion cell. Export again and check text.
7. Rename a source sheet and re-export; both hyperlinks should reach its new name. Save, close and reopen both workbooks and repeat.
8. Set manual calculation, change a precedent used by a formula conclusion, and export. Check fresh result and that manual mode is restored. Repeat with automatic mode.
9. Delete a named conclusion cell or remove a name; export should fail before target writes and suggest rebuilding the index. Rebuild only after repairing/locating the intended Zaver row.
10. Test one account, no matching accounts, missing columns, duplicate codes, a protected target, an outside-folder target and cancellation. Excel settings should remain as before.

Unit coverage in AccountConclusionTransferTests checks account normalization, Excel scalar/array handling and batching with gaps. Desktop Excel tests are necessary for the COM operations and named hyperlinks.

## Validation in the editing environment

The exporter, index, range helpers and existing Excel application-state scope compile against .NET Framework 4.8 and Microsoft.Office.Interop.Excel 16.0.18925.20022 in an isolated compile project. Only workbook identity detection was stubbed for that compilation; it is unchanged in the repository. This is not a full packed-XLL build.

All 19 focused xUnit cases passed in a temporary .NET 8 test project linking the repository helper and test sources. Desktop Excel behavior, named links and timing comparisons remain to be verified on Windows.

## Automatic formula repair

Before export reads conclusions, it validates every index formula. Older tables whose rows all refer to account 013 are repaired in place: only the Conclusion, SourceWorksheet and SourceCell index columns are rewritten. Account-sheet text, formulas and names are not modified by this repair. The repaired formulas are read back and verified before any destination write.

Calculated columns now use a uniform formula with `INDIRECT("_AuditConclusion_"&[@AccountCode])`. Each row resolves its own existing workbook name, retaining leading zeros and named-range row tracking. Excel can propagate the formula safely. INDIRECT is volatile; its use is limited to the small account index, not journal rows.

Regression test in desktop Excel: use the existing faulty index, keep distinct conclusions for 013 and 019, and export directly without Create missing account sheets. Verify both exported texts, an intentionally blank conclusion, unchanged account-sheet formulas/text, and working links. Save/reopen the source and repeat. Also verify a freshly created index and a single-account workbook. The focused unit test detects repeated old formulas and partially corrupted metadata; live Excel calculated-column behavior still requires this Windows check.
