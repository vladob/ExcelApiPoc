# Explicit accounting periods and SIMOP lookup

The fiscal-year label is the year in which the period ends. SIMOP therefore uses
2026 with 2025-10-01 through 2026-09-30. Omitting both dates retains the existing
January–December behavior, including older workbooks without period metadata.
Transaction minimum/maximum dates are not used to infer accounting boundaries.

## Deployment order

1. Run `010_CreatePeriodCandidateFunction.sql` against AuditAddIn. It creates a new
   function; the old calendar-year function remains available to older APIs.
2. Deploy the updated ExcelApiPoc.Api. Existing callers may omit the two dates.
3. Build and install ExcelApiPoc.AddIn using the existing Windows deployment process.
   The add-in checks that the API confirms an explicitly requested custom period.
4. Create a **new** SIMOP audit workbook using U_DENNIK and HL_KNIHA, fiscal year
   **2026**, checkbox **Custom accounting period / Vlastné účtovné obdobie**, From
   **01.10.2025**, To **30.09.2026**. The year must match the period-end year.
   ConversionSummary and reconciliation CSVs are diagnostic outputs, not AJ inputs.

Do not just change the year or dates in an existing workbook's hidden metadata:
its earlier exclusions and calculations need to be rebuilt through a fresh import.
New workbooks save FiscalPeriodStart/End in __ImportSources; journal recalculation
uses those boundaries. Original transaction dates and auditor resolutions remain
preserved. The RegisterUZ lookup requires whole calendar-month boundaries.

## Investigating report availability

Run `020_DiagnosePeriodCandidates.sql` (read-only). It defaults to SIMOP IČO
35924586 and the required period. The first result lists local statements, reports,
data availability, data-table counts and template mappings, including rejected
or deleted records. The next result contains eligible exact-period candidates.
The repeated calendar-year function comparisons have been removed from the
client diagnostic to avoid unnecessary work.

The API now distinguishes:

- No exact-period statement in the local RegisterUZ database: verify synchronization
  and whether that filing actually exists in RegisterUZ.
- An exact-period statement exists, but no report meets the ordinary/public/data/
  template-mapping filters: inspect the diagnostic columns.
- Multiple candidates: existing explicit ambiguity rules remain in effect.

A previous-year report is never substituted for current-period official values.
SQL fixes alone cannot create a missing filing or mapping. No live database change or registry refresh
was performed during implementation.

Example request:

`GET /api/v1/accounting-entities/35924586/calculation-package?fiscalYear=2026&periodStart=2025-10-01&periodEnd=2026-09-30`

Report package/framework version resolution continues to use the existing fiscal
end-year policy; this change adds explicit period selection for registry reports.

## Verification

- Accounting import suite: 210 passed; 51 failed because the required external
  sample-file environment variables were unset. All eight focused period/date
  exception tests passed, including a real staged CSV pipeline with synthetic data.
- API tests: 13 passed, covering boundaries and existing candidate selection.
- Materiality/report-selection tests: 15 passed, including exact-period selection
  and rejection of calendar/previous-period substitutions.
- Add-in source compiled using a temporary .NET Framework 4.8 reference-assembly
  build with the project's source files and dependency versions. This is a compile
  check, not a Windows Excel integration test or an XLL deployment build.
- Supplied SIMOP CSVs: 14,577/14,577 AJ rows included, MD and D both 9,913,977.82.
  The supplied journal was copied to a temporary filename with the correct 2026
  year label; source file contents were not altered.
- Supplied Gelnica CSVs: 54,992/54,992 AJ rows included with the calendar-year default.

Still required in the target environment: execute the migration and diagnostic
SQL; verify API output against the real RegisterUZ database; build/package in
Visual Studio; import in Excel, save/reopen, then recalculate from the journal.
For SIMOP, October–December 2025 must no longer produce 3,321 date exclusions.
Reconciliation differences must remain visible; this change does not balance or
remove source journal entries. Also test a calendar-year Gelnica workbook and an
older workbook without the new metadata columns.

## Calculating without a current-period filing

The updated add-in opts in using `allowPriorPeriodTemplate=true`. Existing API
callers that omit this flag retain exact-period selection. Exact-period responses
retain contract version 1. A template-only response uses contract version 2,
`SelectionSource=PriorPeriodTemplate`, and null FinancialStatementId/FinancialReportId.
Historical IDs and months are returned as separate TemplateEvidence fields.

If no non-deleted exact-period statement exists locally, the API examines the
latest earlier ordinary statement period (ending before the requested period
starts). Historical evidence is limited to public, non-deleted, data-bearing,
non-consolidated reports. The latest period is selected before template mapping
filters; an unsupported latest template does not trigger a search farther back.
All candidates must identify the same period, template and accounting framework,
and calculation must be implemented. Conflicts produce an explicit unavailable
or ambiguous result. Existing but unmapped current-period filings do not trigger
historical fallback.

The identified template, framework version and calculation configuration must pass
existing package applicability checks for the requested fiscal end-year. No
prior-period amounts are returned as current official values. Multiple historical
filings with the same template may identify it even when their amounts differ:
this is template evidence, not selection of an official current-period report.

The workbook records evidence and the reason in `__TemplatePackage` and a visible
**Calculation Basis** worksheet. Its current-period RegisterUZ reference tables
are empty; comparisons remain unavailable and cannot drive residue-based mapping.
Prior-year materiality/reference information remains tied to its own period.
Save/reopen and journal recalculation retain the empty reference tables.

No additional schema migration is required after 010. Deploy the new API first,
then rebuild/install the add-in and create a fresh audit workbook. Optionally run
`030_DiagnoseHistoricalTemplate.sql` in a new SSMS query window. Based on the
provided SIMOP results, expected evidence is report 9861081, statement 6609289,
template 699, period 2024-10 through 2025-09. Runtime package applicability for 2026
still needs verification against the target database.

The API materializes exact-period candidates once and does not read financial
values for zero/one candidate. Multiple-candidate comparisons use a bounded
materialized value set instead of repeated full registry joins. SQL errors are
logged with a trace reference and returned with a clear database-failure message;
resource exhaustion/timeouts return HTTP 503. These changes do not establish the
cause of the previously observed SQL 701 or guarantee performance on an untested
server.

Validation for this follow-up: API tests include historical-template ambiguity,
implementation status, and separation of evidence from official report IDs.
Add-in selector/materiality tests verify no current-year substitution and retain
prior-year figures in their own period. Windows Excel and live SQL execution
remain required before deployment is considered verified.
