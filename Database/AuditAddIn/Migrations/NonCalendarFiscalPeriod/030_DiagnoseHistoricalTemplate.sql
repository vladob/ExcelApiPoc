-- Read-only diagnostic of historical template evidence; no current-period amounts.
-- Run in a new query window (temporary tables are connection-local).
USE [AuditAddIn];
GO
DECLARE @Ico varchar(20) = '35924586', @PeriodFrom char(7) = '2025-10';

SELECT RegisterUzEntityId, Ico, Name, LegalFormCode
INTO #Entity FROM [RegisterUZ].[Registry].[AccountingEntity]
WHERE Ico = @Ico AND IsDeleted = 0;

SELECT fs.* INTO #PriorStatements
FROM [RegisterUZ].[Reporting].[FinancialStatement] fs
JOIN #Entity e ON e.RegisterUzEntityId = fs.RegisterUzEntityId
WHERE fs.IsDeleted = 0 AND fs.StatementType = N'Riadna'
  AND fs.PeriodTo < @PeriodFrom;

DELETE FROM #PriorStatements WHERE PeriodTo <> (SELECT MAX(PeriodTo) FROM #PriorStatements);

SELECT e.RegisterUzEntityId, e.Ico, e.Name, e.LegalFormCode,
       fs.RegisterUzStatementId, fs.ApprovalDate,
       fr.RegisterUzFinancialReportId, fr.RegisterUzTemplateId,
       ISNULL(t.Id, 0) AS LocalTemplateId, ISNULL(ct.AccountFrameworkId, 0) AS AccountFrameworkId, ISNULL(af.Code, N'') AS FrameworkCode,
       CONVERT(bit, ISNULL(ct.CalculationImplemented, 0)) AS CalculationImplemented, fs.SubmissionDate,
       fs.PeriodFrom, fs.PeriodTo
FROM #PriorStatements fs
JOIN #Entity e ON e.RegisterUzEntityId = fs.RegisterUzEntityId
JOIN [RegisterUZ].[Reporting].[FinancialReport] fr ON fr.RegisterUzStatementId = fs.RegisterUzStatementId
LEFT JOIN [Template].[Templates] t ON TRY_CONVERT(bigint, t.ErpId) = fr.RegisterUzTemplateId
LEFT JOIN [Accounts].[CalculationTemplate] ct ON ct.TemplateId = t.Id
LEFT JOIN [Accounts].[AccountFramework] af ON af.Id = ct.AccountFrameworkId
WHERE fr.IsDeleted = 0 AND fr.DataAvailability = N'Verejné'
  AND ISNULL(fs.IsConsolidated, 0) = 0
  AND ISNULL(fs.IsConsolidatedCentralGovernment, 0) = 0
  AND ISNULL(fs.IsSummaryPublicAdministration, 0) = 0
  AND EXISTS (SELECT 1 FROM [RegisterUZ].[Reporting].[FinancialReportTable] rt
              WHERE rt.RegisterUzFinancialReportId = fr.RegisterUzFinancialReportId);
DROP TABLE #PriorStatements;
DROP TABLE #Entity;
