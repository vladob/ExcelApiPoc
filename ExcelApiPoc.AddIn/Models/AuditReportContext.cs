namespace ExcelApiPoc.AddIn.Models
{
    internal sealed class AuditReportContext
    {
        public string Ico { get; set; }
        public int FiscalYear { get; set; }
        public int TemplateErpId { get; set; }
        public string FrameworkCode { get; set; }
        public string SelectionNotice { get; set; }
        public long? TemplateEvidenceStatementId { get; set; }
        public long? TemplateEvidenceReportId { get; set; }
        public string TemplateEvidencePeriodFrom { get; set; }
        public string TemplateEvidencePeriodTo { get; set; }
        public string SelectionSource { get; set; }
        public string RegisterUzReportId { get; set; }
    }
}
