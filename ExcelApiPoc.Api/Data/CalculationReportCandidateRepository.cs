using Microsoft.Data.SqlClient;
using System.Data;

namespace ExcelApiPoc.Api.Data;

public sealed class CalculationReportCandidateRepository
{
    private readonly string _connectionString;

    public CalculationReportCandidateRepository(IConfiguration configuration)
    {
        _connectionString =
            configuration.GetConnectionString("AuditAddIn")
            ?? throw new InvalidOperationException(
                "Connection string 'AuditAddIn' is not configured.");
    }

    public async Task<bool> AccountingEntityExistsAsync(
        string ico,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT CASE WHEN EXISTS
            (
                SELECT 1
                FROM [RegisterUZ].[Registry].[AccountingEntity] AS ae
                WHERE ae.[Ico] = @Ico
                  AND ae.[IsDeleted] = 0
            )
            THEN CONVERT(bit, 1)
            ELSE CONVERT(bit, 0)
            END;
            """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Ico", SqlDbType.VarChar, 20).Value = ico;

        return (bool)(await command.ExecuteScalarAsync(cancellationToken)
            ?? false);
    }

    public async Task<string> DescribePeriodAsync(string ico, CalculationPeriod period, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT DISTINCT fs.PeriodFrom, fs.PeriodTo
            FROM [RegisterUZ].[Registry].[AccountingEntity] ae
            JOIN [RegisterUZ].[Reporting].[FinancialStatement] fs ON fs.RegisterUzEntityId = ae.RegisterUzEntityId
            WHERE ae.Ico = @Ico AND ae.IsDeleted = 0 AND fs.IsDeleted = 0
            ORDER BY fs.PeriodTo DESC, fs.PeriodFrom DESC;
            """;
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Ico", SqlDbType.VarChar, 20).Value = ico;
        var known = new List<string>();
        bool exact = false;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            string from = reader.IsDBNull(0) ? "?" : reader.GetString(0);
            string to = reader.IsDBNull(1) ? "?" : reader.GetString(1);
            exact |= from == period.FromMonth && to == period.ToMonth;
            if (known.Count < 8) known.Add(from + " to " + to);
        }
        return exact
            ? "An exact-period statement exists in the local RegisterUZ database, but no report passed the public/ordinary/data/template-mapping filters. Review the period candidate diagnostic SQL."
            : "No exact-period statement exists in the local RegisterUZ database. Check registry synchronization and filing availability. Known periods: " +
                (known.Count == 0 ? "none." : string.Join(", ", known) + ".") + " No other period was substituted.";
    }

    public async Task<bool> HasStatementAsync(string ico, CalculationPeriod period, CancellationToken token)
    {
        const string sql = """
            SELECT CONVERT(bit, CASE WHEN EXISTS (
                SELECT 1 FROM [RegisterUZ].[Registry].[AccountingEntity] ae
                JOIN [RegisterUZ].[Reporting].[FinancialStatement] fs ON fs.RegisterUzEntityId = ae.RegisterUzEntityId
                WHERE ae.Ico = @Ico AND ae.IsDeleted = 0 AND fs.IsDeleted = 0
                  AND fs.PeriodFrom = @PeriodFrom AND fs.PeriodTo = @PeriodTo
            ) THEN 1 ELSE 0 END);
            """;
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(token);
        await using var command = new SqlCommand(sql, connection);
        AddPeriodParameters(command, ico, period);
        return (bool)(await command.ExecuteScalarAsync(token) ?? false);
    }

    public async Task<IReadOnlyList<CalculationReportCandidate>> GetPriorTemplateCandidatesAsync(
        string ico, CalculationPeriod period, CancellationToken token)
    {
        // Materialize the client's statements before joining report/template tables.
        // Select the latest prior period BEFORE mapping filters: never silently skip
        // a newer, unmapped template in favor of an older supported template.
        const string sql = """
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
            """;
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(token);
        await using var command = new SqlCommand(sql, connection);
        AddPeriodParameters(command, ico, period);
        var candidates = new List<CalculationReportCandidate>();
        await using var reader = await command.ExecuteReaderAsync(token);
        while (await reader.ReadAsync(token))
            candidates.Add(ReadPriorTemplateCandidate(reader));
        return candidates;
    }

    // RegisterUZ uses bigint template IDs; the local template contract uses int.
    // Checked conversion preserves the source type and refuses truncation.
    internal static CalculationReportCandidate ReadPriorTemplateCandidate(IDataRecord reader)
    {
        return new CalculationReportCandidate {
                RegisterUzEntityId = reader.GetInt64(0), Ico = reader.GetString(1),
                EntityName = reader.IsDBNull(2) ? null : reader.GetString(2),
                LegalFormCode = reader.IsDBNull(3) ? null : reader.GetString(3),
                FinancialStatementId = reader.GetInt64(4), ApprovalDate = reader.IsDBNull(5) ? null : reader.GetDateTime(5),
                FinancialReportId = reader.GetInt64(6), RegisterUzTemplateId = checked((int)reader.GetInt64(7)),
                TemplateId = reader.GetInt32(8), AccountFrameworkId = reader.GetInt32(9),
                FrameworkCode = reader.GetString(10), CalculationImplemented = reader.GetBoolean(11),
                SubmissionDate = reader.IsDBNull(12) ? null : reader.GetDateTime(12),
                PeriodFrom = reader.GetString(13), PeriodTo = reader.GetString(14)
        };
    }

    private static void AddPeriodParameters(SqlCommand command, string ico, CalculationPeriod period)
    {
        command.Parameters.Add("@Ico", SqlDbType.VarChar, 20).Value = ico;
        command.Parameters.Add("@PeriodFrom", SqlDbType.Char, 7).Value = period.FromMonth;
        command.Parameters.Add("@PeriodTo", SqlDbType.Char, 7).Value = period.ToMonth;
    }

    public async Task<IReadOnlyList<CalculationReportCandidate>> GetAsync(
        string ico,
        int fiscalYear,
        CancellationToken cancellationToken, DateTime? periodStart = null, DateTime? periodEnd = null)
    {
        var period = CalculationPeriod.Resolve(fiscalYear, periodStart, periodEnd);
        const string sql = """
            SELECT c.*, fs.ApprovalDate, fs.SubmissionDate, fr.CurrencyCode
            INTO #Candidates
            FROM [Accounts].[GetCalculationReportCandidatesForPeriod](@Ico, @PeriodFrom, @PeriodTo) c
            JOIN [RegisterUZ].[Reporting].[FinancialStatement] fs ON fs.RegisterUzStatementId = c.RegisterUzStatementId
            JOIN [RegisterUZ].[Reporting].[FinancialReport] fr ON fr.RegisterUzFinancialReportId = c.RegisterUzFinancialReportId;

            IF (SELECT COUNT(*) FROM #Candidates) < 2
            BEGIN
                SELECT RegisterUzEntityId, Ico, EntityName, LegalFormCode,
                       RegisterUzStatementId, ApprovalDate, RegisterUzFinancialReportId,
                       RegisterUzTemplateId, TemplateId, AccountFrameworkId, FrameworkCode,
                       CalculationImplemented, SubmissionDate, CONVERT(bit, 0) AS ContentMatchesFirstCandidate
                FROM #Candidates;
                RETURN;
            END;

            SELECT t.RegisterUzFinancialReportId, t.TableOrdinal, v.ValueOrdinal,
                   v.RowOrdinal, v.DataColumnOrdinal, v.NumericValue, v.SourceValue
            INTO #CandidateValues
            FROM [RegisterUZ].[Reporting].[FinancialReportTable] t
            LEFT JOIN [RegisterUZ].[Reporting].[FinancialReportValue] v ON v.FinancialReportTableId = t.FinancialReportTableId
            WHERE EXISTS (SELECT 1 FROM #Candidates c WHERE c.RegisterUzFinancialReportId = t.RegisterUzFinancialReportId);

            SELECT
                c.[RegisterUzEntityId],
                c.[Ico],
                c.[EntityName],
                c.[LegalFormCode],
                c.[RegisterUzStatementId],
                fs.[ApprovalDate],
                c.[RegisterUzFinancialReportId],
                c.[RegisterUzTemplateId],
                c.[TemplateId],
                c.[AccountFrameworkId],
                c.[FrameworkCode],
                c.[CalculationImplemented],
                fs.[SubmissionDate],
                CONVERT(bit, CASE WHEN
                    (fr.[CurrencyCode] = referenceReport.[CurrencyCode] OR
                     (fr.[CurrencyCode] IS NULL AND referenceReport.[CurrencyCode] IS NULL))
                    AND EXISTS
                    (
                        SELECT 1
                        FROM #CandidateValues AS v
                        WHERE v.[RegisterUzFinancialReportId] = c.[RegisterUzFinancialReportId]
                          AND v.[NumericValue] IS NOT NULL
                    )
                    AND NOT EXISTS
                    (
                        SELECT v.[TableOrdinal], v.[ValueOrdinal], v.[RowOrdinal],
                            v.[DataColumnOrdinal], v.[NumericValue],
                            CASE WHEN v.[NumericValue] IS NULL THEN v.[SourceValue] END
                        FROM #CandidateValues AS v
                        WHERE v.[RegisterUzFinancialReportId] = c.[RegisterUzFinancialReportId]
                        EXCEPT
                        SELECT v.[TableOrdinal], v.[ValueOrdinal], v.[RowOrdinal],
                            v.[DataColumnOrdinal], v.[NumericValue],
                            CASE WHEN v.[NumericValue] IS NULL THEN v.[SourceValue] END
                        FROM #CandidateValues AS v
                        WHERE v.[RegisterUzFinancialReportId] = referenceReport.[RegisterUzFinancialReportId]
                    )
                    AND NOT EXISTS
                    (
                        SELECT v.[TableOrdinal], v.[ValueOrdinal], v.[RowOrdinal],
                            v.[DataColumnOrdinal], v.[NumericValue],
                            CASE WHEN v.[NumericValue] IS NULL THEN v.[SourceValue] END
                        FROM #CandidateValues AS v
                        WHERE v.[RegisterUzFinancialReportId] = referenceReport.[RegisterUzFinancialReportId]
                        EXCEPT
                        SELECT v.[TableOrdinal], v.[ValueOrdinal], v.[RowOrdinal],
                            v.[DataColumnOrdinal], v.[NumericValue],
                            CASE WHEN v.[NumericValue] IS NULL THEN v.[SourceValue] END
                        FROM #CandidateValues AS v
                        WHERE v.[RegisterUzFinancialReportId] = c.[RegisterUzFinancialReportId]
                    )
                    THEN 1 ELSE 0 END) AS [ContentMatchesFirstCandidate]
            FROM #Candidates AS c
            INNER JOIN [RegisterUZ].[Reporting].[FinancialStatement] AS fs
                ON fs.[RegisterUzStatementId] = c.[RegisterUzStatementId]
            INNER JOIN [RegisterUZ].[Reporting].[FinancialReport] AS fr
                ON fr.[RegisterUzFinancialReportId] = c.[RegisterUzFinancialReportId]
            CROSS APPLY
            (
                SELECT TOP (1) r.[RegisterUzFinancialReportId], r.[CurrencyCode]
                FROM #Candidates AS firstCandidate
                JOIN [RegisterUZ].[Reporting].[FinancialReport] AS r
                    ON r.[RegisterUzFinancialReportId] = firstCandidate.[RegisterUzFinancialReportId]
                ORDER BY firstCandidate.[RegisterUzFinancialReportId]
            ) AS referenceReport
            ORDER BY
                c.[RegisterUzFinancialReportId];
            """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Ico", SqlDbType.VarChar, 20).Value = ico;
        command.Parameters.Add("@PeriodFrom", SqlDbType.Char, 7).Value = period.FromMonth;
        command.Parameters.Add("@PeriodTo", SqlDbType.Char, 7).Value = period.ToMonth;

        var candidates = new List<CalculationReportCandidate>();

        await using SqlDataReader reader =
            await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            candidates.Add(new CalculationReportCandidate
            {
                RegisterUzEntityId = reader.GetInt64(0),
                Ico = reader.GetString(1),
                EntityName = reader.IsDBNull(2) ? null : reader.GetString(2),
                LegalFormCode = reader.IsDBNull(3) ? null : reader.GetString(3),
                FinancialStatementId = reader.GetInt64(4),
                ApprovalDate = reader.IsDBNull(5) ? null : reader.GetDateTime(5),
                FinancialReportId = reader.GetInt64(6),
                RegisterUzTemplateId = reader.GetInt32(7),
                TemplateId = reader.GetInt32(8),
                AccountFrameworkId = reader.GetInt32(9),
                FrameworkCode = reader.GetString(10),
                CalculationImplemented = reader.GetBoolean(11),
                SubmissionDate = reader.IsDBNull(12) ? null : reader.GetDateTime(12),
                ContentMatchesFirstCandidate = reader.GetBoolean(13)
            });
        }

        return candidates;
    }
}
