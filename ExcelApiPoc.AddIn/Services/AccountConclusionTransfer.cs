using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ExcelApiPoc.AddIn.Services
{
    internal static class AccountConclusionTransfer
    {
        // A calculated column must use the current row, never a fixed account name.
        internal static readonly string[] IndexFormulas =
        {
            "=IF(INDIRECT(\"_AuditConclusion_\"&[@AccountCode])=\"\",\"\",INDIRECT(\"_AuditConclusion_\"&[@AccountCode]))",
            "=IFERROR(MID(CELL(\"filename\",INDIRECT(\"_AuditConclusion_\"&[@AccountCode])),FIND(\"]\",CELL(\"filename\",INDIRECT(\"_AuditConclusion_\"&[@AccountCode])))+1,31),\"\")",
            "=\"_AuditConclusion\""
        };

        internal static bool IndexFormulasMatch(object formulas, int rows)
        {
            for (int row = 1; row <= rows; row++)
                for (int column = 1; column <= IndexFormulas.Length; column++)
                    if (!string.Equals(Convert.ToString(ValueAt(formulas, row, column + 1), CultureInfo.InvariantCulture),
                        IndexFormulas[column - 1], StringComparison.OrdinalIgnoreCase)) return false;
            return true;
        }

        internal static string ConclusionFormula(int row) => "=IF(A" + row + "=\"\",\"\"," + Lookup(row, "Conclusion") + ")";
        private static string Lookup(int row, string column) => "XLOOKUP(RIGHT(\"000\"&A" + row + ",3),RIGHT(\"000\"&AuditAccountConclusions[AccountCode],3),AuditAccountConclusions[" + column + "]&\"\",\"\",0)";
        internal static string LinkFormula(int row)
        {
            string book = Lookup(row, "SourceWorkbook"), sheet = Lookup(row, "SourceWorksheet"), cell = Lookup(row, "SourceCell");
            return "=IF(OR(A" + row + "=\"\"," + book + "=\"\"," + sheet + "=\"\"," + cell + "=\"\"),\"\",HYPERLINK(" + book + "&\"#'\"&SUBSTITUTE(" + sheet + ",\"'\",\"''\")&\"'!\"&" + cell + ",\"↗\"))";
        }

        internal static string Normalize(object value)
        {
            string code = (Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty).Trim();
            if (code.Length < 1 || code.Length > 3 || code.Any(c => c < '0' || c > '9'))
                throw new InvalidOperationException("Invalid synthetic account code: " + code);
            return code.PadLeft(3, '0');
        }

        internal static object ValueAt(object values, int row, int column)
        {
            var array = values as object[,];
            return array == null ? values : array[row - 1 + array.GetLowerBound(0), column - 1 + array.GetLowerBound(1)];
        }

        // Group adjacent target rows so unrelated rows and formulas are never rewritten.
        internal static List<int[]> Runs(IEnumerable<int> rows)
        {
            int[] sorted = rows.Distinct().OrderBy(x => x).ToArray();
            var result = new List<int[]>();
            foreach (int row in sorted)
            {
                if (result.Count == 0 || result[result.Count - 1][1] + 1 != row) result.Add(new[] { row, row });
                else result[result.Count - 1][1] = row;
            }
            return result;
        }
    }
}
