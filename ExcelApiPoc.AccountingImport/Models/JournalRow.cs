using System;

namespace ExcelApiPoc.AccountingImport.Models
{
    public enum JournalRecordKind
    {
        Normal = 0,
        Opening = 1,
        Closing = 2
    }

    public enum JournalDateExceptionResolution
    {
        Excluded = 0,
        OriginalIncluded = 1,
        ModifiedIncluded = 2
    }

    public sealed class JournalRow
    {
        public System.Collections.Generic.Dictionary<string,string> SourceFields { get; set; } = new System.Collections.Generic.Dictionary<string,string>();
        public int SequenceNumber { get; set; }
        public int SourceRecordNumber { get; set; }
        public int? SourceStartLineNumber { get; set; }
        public int? SourceEndLineNumber { get; set; }
        public string SourceLocation { get; set; }
        public bool TextNormalizationApplied { get; set; }
        public string DocumentType { get; set; }
        public string DocumentNumber { get; set; }
        public DateTime PostingDate { get; set; }
        public JournalDateExceptionResolution? DateExceptionResolution { get; set; }
        // Transient parser provenance, never persisted as an auditor decision.
        internal bool AutomaticCalendarDateExclusion { get; set; }
        internal DateTime? ReviewedAccountingDate { get; set; }
        public DateTime? CorrectedPostingDate { get; set; }
        public DateTime EffectivePostingDate
        {
            get
            {
                return DateExceptionResolution ==
                           JournalDateExceptionResolution.ModifiedIncluded &&
                       CorrectedPostingDate.HasValue
                    ? CorrectedPostingDate.Value
                    : PostingDate;
            }
        }
        public string Description { get; set; }
        public JournalRecordKind RecordKind { get; set; }
        public bool UsedForReportCalculation
        {
            get
            {
                return RecordKind != JournalRecordKind.Closing &&
                       DateExceptionResolution !=
                       JournalDateExceptionResolution.Excluded;
            }
        }
        public string DebitAccount { get; set; }
        public decimal? DebitAmount { get; set; }
        public string DebitSection { get; set; }
        public string DebitItem { get; set; }
        public string DebitFundingSource { get; set; }
        public string DebitCostCenter { get; set; }
        public string DebitOrder { get; set; }
        public string CreditAccount { get; set; }
        public decimal? CreditAmount { get; set; }
        public string CreditSection { get; set; }
        public string CreditItem { get; set; }
        public string CreditFundingSource { get; set; }
        public string CreditCostCenter { get; set; }
        public string CreditOrder { get; set; }
    }
}
