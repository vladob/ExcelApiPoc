-- Read-only. Run after 010; adjust the parameters for another client/period.
USE [AuditAddIn];
GO
DECLARE @Ico varchar(20) = '35924586',
        @PeriodFrom char(7) = '2025-10', @PeriodTo char(7) = '2026-09';

-- All locally synchronized statements, including previous and deleted filings.
-- LEFT JOINs expose missing reports and missing template mappings.
SELECT ae.Ico, ae.Name, ae.IsDeleted AS EntityDeleted,
       fs.RegisterUzStatementId, fs.PeriodFrom, fs.PeriodTo,
       CASE WHEN fs.PeriodFrom = @PeriodFrom AND fs.PeriodTo = @PeriodTo THEN 1 ELSE 0 END AS ExactPeriod,
       fs.StatementType, fs.IsDeleted AS StatementDeleted,
       fr.RegisterUzFinancialReportId, fr.RegisterUzTemplateId,
       fr.DataAvailability, fr.IsDeleted AS ReportDeleted,
       (SELECT COUNT(*) FROM [RegisterUZ].[Reporting].[FinancialReportTable] rt
        WHERE rt.RegisterUzFinancialReportId = fr.RegisterUzFinancialReportId) AS DataTableCount,
       t.Id AS LocalTemplateId, ct.AccountFrameworkId, ct.CalculationImplemented
FROM [RegisterUZ].[Registry].[AccountingEntity] ae
LEFT JOIN [RegisterUZ].[Reporting].[FinancialStatement] fs ON fs.RegisterUzEntityId = ae.RegisterUzEntityId
LEFT JOIN [RegisterUZ].[Reporting].[FinancialReport] fr ON fr.RegisterUzStatementId = fs.RegisterUzStatementId
LEFT JOIN [Template].[Templates] t ON TRY_CONVERT(bigint, t.ErpId) = fr.RegisterUzTemplateId
LEFT JOIN [Accounts].[CalculationTemplate] ct ON ct.TemplateId = t.Id
WHERE ae.Ico = @Ico
ORDER BY fs.PeriodTo DESC, fs.RegisterUzStatementId, fr.RegisterUzFinancialReportId;

-- Eligible exact-period candidates. Zero rows is an explicit unavailable result.
SELECT * FROM [Accounts].[GetCalculationReportCandidatesForPeriod](@Ico, @PeriodFrom, @PeriodTo);

-- Calendar-year compatibility: both queries should return zero rows.
SELECT * FROM [Accounts].[GetCalculationReportCandidates](@Ico, 2026)
EXCEPT SELECT * FROM [Accounts].[GetCalculationReportCandidatesForPeriod](@Ico, '2026-01', '2026-12');
SELECT * FROM [Accounts].[GetCalculationReportCandidatesForPeriod](@Ico, '2026-01', '2026-12')
EXCEPT SELECT * FROM [Accounts].[GetCalculationReportCandidates](@Ico, 2026);
