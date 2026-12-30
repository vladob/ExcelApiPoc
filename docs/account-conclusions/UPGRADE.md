# Workbook preparation during conclusion export

No additional ribbon button is required. Export opens the selected destination without updating links or enabling its VBA, then performs read-only compatibility checks before index preparation or conclusion writes.

## Checks and approval

Source: require the reserved index worksheet/table and its four columns, indexed workbook names and sufficient local conclusion names. For an unstamped workbook, also compare account-table count against index count. The normal export retains formula repair and named-range validation. Missing integration triggers the existing source migration, which preserves existing conclusion text/formulas and inserts missing Zaver rows.

Destination: a successful preparation/export records a hidden `_AuditConclusionTargetVersion` name referring to `=1`. Stamped workbooks with the seven expected table columns take the quick path. Unstamped workbooks are inspected once: visible sheets containing the marker in column A, list validations in column A below it, and C/A cells on the next row. Both 530 and 560 naming variants are supported; discovery does not depend on worksheet names. Dropdown accounts are normalized to three digits. Unresolvable lists, unrelated reserved-sheet content and unsafe merged layouts stop inspection without workbook edits. Missing columns/accounts/formulas trigger preparation. Existing conclusions-table data is retained. Export still skips source accounts absent from the legacy dropdowns/table.

A single Yes/No confirmation defaults to No. It names affected workbooks and reports the number of populated non-integration comment/link cells that will be replaced. No cancels export without content edits (a destination opened for inspection remains open). Existing recognised conclusion/link formulas are retained. The source and destination are not saved automatically.

After Yes, SaveCopyAs creates timestamped, uniquely named copies beside each workbook requiring an upgrade. All required backups must succeed before any upgrade begins. Copies include current in-memory edits. Source cells are not overwritten. Destination comment/link cells may be overwritten as described in the confirmation. Backups preserve the previous contents. Unexpected failures may leave partial upgrades; the error reports this and includes completed backup paths. There is no automatic rollback.

The completion message includes preparation results and backup paths. Upgrade execution is timed; time spent answering the confirmation is excluded. Version markers are written after successful preparation/export. Existing complete pre-version workbooks are adopted without an upgrade prompt.

## Desktop Excel acceptance tests

Use copies of both workbooks, including an old source and an original legacy workbook.

1. Old pair: export, read the upgrade warning, choose No. Confirm source texts/formulas, worksheet/table counts and destination comment cells are unchanged. No backup should be created.
2. Repeat and choose Yes. Check both backups exist and open, source conclusions remain identical, missing Zaver rows are present, hidden index/names exist, and the legacy table includes dropdown accounts with leading zeros.
3. Check all discovered legacy comment/link pairs, including merged cells and bank loans. Test a worksheet name containing an apostrophe. Confirm existing target-table text for unmatched accounts remains intact.
4. Check the completion message for preparation and backup paths; save both workbooks. Export again: no upgrade prompt or extra backups.
5. Prepared pre-version pair: no destructive upgrade prompt; successful export records version names. Missing-source-only and missing-destination-only cases should name and back up only the affected workbook.
6. Deny backup-folder write access: export must stop before upgrade writes. Test protection, duplicate/invalid destination codes, an unrelated ZaveryUctov sheet and an occupied range beside/below the table.
7. Verify native and arrow links, distinct account conclusions, deliberate blank conclusions, and skipped accounts. Test manual and automatic calculation and ensure Excel settings are restored after cancellation/failure.
8. Reopen backups to confirm pre-upgrade manual comments and unsaved source edits were retained.

## Validation performed here

The exporter, upgrade service, index and helpers compile against .NET Framework 4.8 and Excel interop with zero warnings/errors. Nineteen focused helper tests pass. A read-only XML check of the revised legacy workbook found the expected 79 sections on 16 sheets and 244 dropdown accounts. Desktop Excel COM operations, approval UI, SaveCopyAs and full packed-XLL build still require the Windows tests above.

## Stručný návod pre audítora

Pri kliknutí na **Export account conclusions** doplnok skontroluje pripravenosť oboch zošitov. Ak je potrebná aktualizácia, zobrazí dotknuté zošity a počet neprázdnych buniek, ktorých obsah nahradí vzorcami. Voľba **No** zruší export bez úprav obsahu. Voľba **Yes** vytvorí záložné kópie, vykoná aktualizáciu a pokračuje v exporte.

Závery na účtových hárkoch zdrojového zošita zostávajú zachované. Pôvodné komentáre nahradené v cieľovom zošite zostávajú dostupné v záložnej kópii. Cesty k zálohám sa zobrazia vo výslednej správe. Po kontrole výsledku ulož oba zošity. Pri ďalšom exporte sa aktualizácia už nevyžaduje, pokiaľ kontrola nezistí chýbajúcu potrebnú štruktúru.

## Empty destination rows

Completely empty table rows are ignored during compatibility checks and export. Physical row numbers are retained, so text and links still reach the correct accounts across gaps. Rows with content or formulas but no AccountCode stop with a row-specific message; they are not silently dropped. Existing empty rows are left in place.

New tables are populated as an ordinary range before table creation, avoiding placeholder-row creation/deletion. Existing tables are extended once and missing codes are written in bulk. Regression: repeat export with blank rows at the start, between accounts and at the end; verify matching text and hyperlinks, then save/reopen and repeat. Also verify a populated row without an account stops before writes. No dropdown selection is required to populate the account list.
