namespace ExcelApiPoc.Api.Data;

public sealed record CalculationReportCandidate
{
    public string PeriodFrom { get; init; } = string.Empty;
    public string PeriodTo { get; init; } = string.Empty;
    public long RegisterUzEntityId { get; init; }
    public string Ico { get; init; } = string.Empty;
    public string? EntityName { get; init; }
    public string? LegalFormCode { get; init; }
    public long FinancialStatementId { get; init; }
    public DateTime? ApprovalDate { get; init; }
    public DateTime? SubmissionDate { get; init; }
    public bool ContentMatchesFirstCandidate { get; init; }
    public long FinancialReportId { get; init; }
    public int RegisterUzTemplateId { get; init; }
    public int TemplateId { get; init; }
    public int AccountFrameworkId { get; init; }
    public string FrameworkCode { get; init; } = string.Empty;
    public bool CalculationImplemented { get; init; }
}
