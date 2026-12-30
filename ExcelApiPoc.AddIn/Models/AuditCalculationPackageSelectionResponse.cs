using System;

namespace ExcelApiPoc.AddIn.Models
{
    internal sealed class AuditCalculationPackageSelectionResponse
    {
        public int ContractVersion { get; set; }
        public DateTime GeneratedAtUtc { get; set; }
        public string Ico { get; set; }
        public int FiscalYear { get; set; }
        public DateTime? PeriodStart { get; set; }
        public DateTime? PeriodEnd { get; set; }
        public long RegisterUzEntityId { get; set; }
        public string EntityName { get; set; }
        public string LegalFormCode { get; set; }
        public long? FinancialStatementId { get; set; }
        public long? FinancialReportId { get; set; }
        public string SelectionSource { get; set; }
        public string SelectionNotice { get; set; }
        public long? TemplateEvidenceStatementId { get; set; }
        public long? TemplateEvidenceReportId { get; set; }
        public string TemplateEvidencePeriodFrom { get; set; }
        public string TemplateEvidencePeriodTo { get; set; }
        public bool IsTemplateOnly => ContractVersion == 2 && SelectionSource == "PriorPeriodTemplate";
        public void ValidateTemplateEvidence(DateTime requestedStart)
        {
            if (!IsTemplateOnly) return;
            DateTime first, last;
            if (FinancialReportId.HasValue || FinancialStatementId.HasValue ||
                !(TemplateEvidenceReportId > 0) || !(TemplateEvidenceStatementId > 0) ||
                !DateTime.TryParseExact(TemplateEvidencePeriodFrom, "yyyy-MM", System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out first) ||
                !DateTime.TryParseExact(TemplateEvidencePeriodTo, "yyyy-MM", System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out last) || first > last ||
                new DateTime(last.Year, last.Month, DateTime.DaysInMonth(last.Year, last.Month)) >= requestedStart.Date)
                throw new InvalidOperationException("Invalid historical template evidence; current-period official values must remain separate.");
        }
        public int RegisterUzTemplateId { get; set; }
        public AuditTemplatePackageResponse CalculationPackage { get; set; }
    }
}
