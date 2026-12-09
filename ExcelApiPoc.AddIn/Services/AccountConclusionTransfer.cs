using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ExcelApiPoc.AddIn.Services
{
    internal static class AccountConclusionTransfer
    {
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
