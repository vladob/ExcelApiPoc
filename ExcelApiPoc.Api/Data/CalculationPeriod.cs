using System.Globalization;

namespace ExcelApiPoc.Api.Data;

public sealed record CalculationPeriod(DateTime Start, DateTime End)
{
    public string FromMonth => Start.ToString("yyyy-MM", CultureInfo.InvariantCulture);
    public string ToMonth => End.ToString("yyyy-MM", CultureInfo.InvariantCulture);
    public static CalculationPeriod Resolve(int fiscalYear, DateTime? start, DateTime? end)
    {
        if (fiscalYear < 1900 || fiscalYear > 9999)
            throw new ArgumentException("Fiscal year must be between 1900 and 9999.");
        if (start.HasValue != end.HasValue)
            throw new ArgumentException("Supply both periodStart and periodEnd or neither.");
        var first = start?.Date ?? new DateTime(fiscalYear, 1, 1);
        var last = end?.Date ?? new DateTime(fiscalYear, 12, 31);
        if (first.Year < 1900 || first > last || last.Year != fiscalYear)
            throw new ArgumentException("Invalid accounting period; fiscalYear must be the period-end year.");
        if (first.Day != 1 || last.Day != DateTime.DaysInMonth(last.Year, last.Month))
            throw new ArgumentException("RegisterUZ calculation-package lookup requires whole-month period boundaries.");
        return new CalculationPeriod(first, last);
    }
}
