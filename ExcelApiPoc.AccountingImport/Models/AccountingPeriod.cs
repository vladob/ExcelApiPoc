using System;

namespace ExcelApiPoc.AccountingImport.Models
{
    // FiscalYear is the period-end year. Omitted boundaries preserve legacy calendar years.
    public sealed class AccountingPeriod
    {
        public DateTime Start { get; }
        public DateTime End { get; }
        private AccountingPeriod(DateTime start, DateTime end) { Start = start; End = end; }
        public bool Contains(DateTime value) => value != DateTime.MinValue && value.Date >= Start && value.Date <= End;
        public static AccountingPeriod Resolve(int fiscalYear, DateTime? start = null, DateTime? end = null)
        {
            if (fiscalYear < 1900 || fiscalYear > 9999) throw new ArgumentOutOfRangeException(nameof(fiscalYear));
            if (start.HasValue != end.HasValue) throw new ArgumentException("Supply both accounting-period boundaries or neither.");
            var first = start?.Date ?? new DateTime(fiscalYear, 1, 1);
            var last = end?.Date ?? new DateTime(fiscalYear, 12, 31);
            if (first.Year < 1900 || first > last || last.Year != fiscalYear)
                throw new ArgumentException("Invalid accounting period. Fiscal year must equal the period-end year.");
            return new AccountingPeriod(first, last);
        }
        public override string ToString() => Start.ToString("yyyy-MM-dd") + " to " + End.ToString("yyyy-MM-dd");
    }
}
