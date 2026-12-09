using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using Excel = Microsoft.Office.Interop.Excel;

namespace ExcelApiPoc.AddIn.Services
{
    internal sealed class AccountConclusion
    {
        public string Account, Text, Sheet, Cell;
    }

    internal static class AccountConclusionIndex
    {
        internal const string SheetName = "_AccountConclusions";
        internal const string TableName = "AuditAccountConclusionSources";
        internal const string NamePrefix = "_AuditConclusion_";
        private const string Marker = "ExcelApiPoc.AccountConclusionIndex.v1";

        internal static Excel.ListObject Find(Excel.Workbook workbook, bool validate = true)
        {
            Excel.Worksheet sheet = FindWorksheet(workbook, SheetName);
            if (sheet == null) return null;
            if (Convert.ToString((object)((Excel.Range)sheet.Cells[1, 1]).Value2) != Marker)
                throw new InvalidOperationException("The reserved worksheet " + SheetName + " contains unrelated content.");
            foreach (Excel.ListObject table in sheet.ListObjects)
                if (table.Name == TableName)
                {
                    if (!validate) return table;
                    string[] headers = { "AccountCode", "Conclusion", "SourceWorksheet", "SourceCell" };
                    if (table.ListColumns.Count != headers.Length)
                        throw new InvalidOperationException("Invalid conclusion index columns. Run Create missing account sheets to repair it.");
                    for (int i = 0; i < headers.Length; i++)
                        if (table.ListColumns[i + 1].Name != headers[i])
                            throw new InvalidOperationException("Invalid conclusion index column: " + headers[i]);
                    return table;
                }
            return null;
        }

        internal static void Rebuild(Excel.Workbook workbook)
        {
            using (new AccountConclusionCalculationScope(workbook.Application))
                RebuildCore(workbook);
        }

        private static void RebuildCore(Excel.Workbook workbook)
        {
            // Discover first. Only the later migration step may add a new empty Zaver row.
            var locations = new List<Tuple<string, Excel.Worksheet, int, bool>>();
            var accounts = new HashSet<string>(StringComparer.Ordinal);
            foreach (Excel.Worksheet sheet in workbook.Worksheets)
            {
                foreach (Excel.ListObject table in sheet.ListObjects)
                {
                    if (!table.Name.StartsWith("AccountDetail_", StringComparison.OrdinalIgnoreCase)) continue;
                    string account = AccountConclusionTransfer.Normalize(table.Name.Substring("AccountDetail_".Length));
                    if (!accounts.Add(account)) throw new InvalidOperationException("Duplicate source account " + account);
                    int start = table.Range.Row + table.Range.Rows.Count;
                    int end = sheet.UsedRange.Row + sheet.UsedRange.Rows.Count - 1;
                    int conclusionRow = 0, lastCategory = 0;
                    // Read in blocks: a bloated UsedRange must not result in millions of COM calls.
                    for (int first = start; first <= end; first += 4096)
                    {
                        int last = Math.Min(end, first + 4095);
                        object values = sheet.Range[sheet.Cells[first, 1], sheet.Cells[last, 1]].Value2;
                        for (int offset = 0; offset <= last - first; offset++)
                        {
                            string label = Convert.ToString(AccountConclusionTransfer.ValueAt(values, offset + 1, 1), CultureInfo.InvariantCulture).Trim();
                            if (string.Equals(label, "Zaver", StringComparison.OrdinalIgnoreCase) || string.Equals(label, "Záver", StringComparison.OrdinalIgnoreCase))
                            {
                                if (conclusionRow != 0) throw new InvalidOperationException("Multiple Zaver rows on sheet " + sheet.Name);
                                conclusionRow = first + offset;
                            }
                            if (label == "Správnosť určenia obdobia")
                            {
                                if (lastCategory != 0) throw new InvalidOperationException("Multiple final assessment rows on sheet " + sheet.Name);
                                lastCategory = first + offset;
                            }
                        }
                    }
                    bool insert = conclusionRow == 0;
                    if (insert && (lastCategory == 0 || lastCategory >= 1048576))
                        throw new InvalidOperationException("Cannot locate the assessment section on sheet " + sheet.Name + ". Add a Zaver label below it and retry.");
                    if (sheet.ProtectContents) throw new InvalidOperationException("Unprotect account sheet " + sheet.Name + " before preparing its conclusion reference.");
                    locations.Add(Tuple.Create(account, sheet, insert ? lastCategory + 1 : conclusionRow, insert));
                }
            }
            Excel.ListObject existing = Find(workbook, validate: false);
            Excel.Worksheet indexSheet = FindWorksheet(workbook, SheetName);
            var names = GetGlobalNames(workbook);
            if (indexSheet != null && indexSheet.ProtectContents)
                throw new InvalidOperationException("Unprotect the conclusion index worksheet first.");
            if (workbook.ProtectStructure) throw new InvalidOperationException("Unprotect the workbook structure before preparing the conclusion index.");
            Excel.Worksheet active = workbook.ActiveSheet as Excel.Worksheet;
            bool fill = workbook.Application.AutoCorrect.AutoFillFormulasInLists;
            try
            {
                workbook.Application.AutoCorrect.AutoFillFormulasInLists = false;
                if (indexSheet == null)
                {
                    indexSheet = (Excel.Worksheet)workbook.Worksheets.Add(After: workbook.Worksheets[workbook.Worksheets.Count]);
                    indexSheet.Name = SheetName;
                    ((Excel.Range)indexSheet.Cells[1, 1]).Value2 = Marker;
                }
                for (int i = 0; i < locations.Count; i++)
                {
                    var location = locations[i];
                    Excel.Worksheet sheet = location.Item2;
                    int row = location.Item3;
                    if (location.Item4)
                    {
                        // Insert rather than overwrite any existing assessment, text or formula.
                        ((Excel.Range)sheet.Rows[row]).Insert(Excel.XlInsertShiftDirection.xlShiftDown);
                        ((Excel.Range)sheet.Cells[row, 1]).Value2 = "Zaver";
                        ((Excel.Range)sheet.Cells[row, 1]).Font.Bold = true;
                        ((Excel.Range)sheet.Cells[row, 4]).NumberFormat = "@";
                        ((Excel.Range)sheet.Cells[row, 4]).WrapText = true;
                    }
                    string name = NamePrefix + location.Item1;
                    string reference = "='" + sheet.Name.Replace("'", "''") + "'!$D$" + row;
                    sheet.Names.Add(Name: "'" + sheet.Name.Replace("'", "''") + "'!_AuditConclusion", RefersTo: reference, Visible: false);
                    names.TryGetValue(name, out Excel.Name named);
                    if (named == null) workbook.Names.Add(Name: name, RefersTo: reference, Visible: false);
                    else named.RefersTo = reference;

                }
                if (existing != null) existing.Delete();
                indexSheet.Range["A3:D3"].Value2 = new object[,] { { "AccountCode", "Conclusion", "SourceWorksheet", "SourceCell" } };
                Excel.Range range = indexSheet.Range["A3:D" + (3 + Math.Max(1, locations.Count))];
                range.ClearContents();
                indexSheet.Range["A3:D3"].Value2 = new object[,] { { "AccountCode", "Conclusion", "SourceWorksheet", "SourceCell" } };
                Excel.ListObject created = indexSheet.ListObjects.Add(Excel.XlListObjectSourceType.xlSrcRange, range, Type.Missing, Excel.XlYesNoGuess.xlYes, Type.Missing);
                created.Name = TableName;
                created.ListColumns[1].Range.NumberFormat = "@";
                if (locations.Count > 0)
                {
                    var accountValues = new object[locations.Count, 1];
                    for (int i = 0; i < locations.Count; i++) accountValues[i, 0] = locations[i].Item1;
                    created.ListColumns[1].DataBodyRange.Value2 = accountValues;
                    EnsureFormulas(created);
                }
                else created.ListRows[1].Delete();
                active?.Activate();
                indexSheet.Visible = Excel.XlSheetVisibility.xlSheetVeryHidden;
            }
            finally
            {
                workbook.Application.AutoCorrect.AutoFillFormulasInLists = fill;
                active?.Activate();
            }
        }

        internal static void EnsureFormulas(Excel.ListObject table)
        {
            Excel.Range body = table.DataBodyRange;
            if (body == null) return;
            int rows = body.Rows.Count;
            if (AccountConclusionTransfer.IndexFormulasMatch((object)body.Formula, rows)) return;
            Excel.Worksheet sheet = (Excel.Worksheet)table.Parent;
            if (sheet.ProtectContents)
                throw new InvalidOperationException("Unprotect the conclusion index worksheet to repair its formulas.");
            // Repair only the internal index. Account cells and defined names are untouched.
            // Uniform structured formulas are safe even when Excel fills calculated columns.
            for (int column = 0; column < AccountConclusionTransfer.IndexFormulas.Length; column++)
            {
                Excel.Range target = table.ListColumns[column + 2].DataBodyRange;
                target.NumberFormat = "General";
                target.Formula = AccountConclusionTransfer.IndexFormulas[column];
            }
            if (!AccountConclusionTransfer.IndexFormulasMatch((object)body.Formula, rows))
                throw new InvalidOperationException("Conclusion index formula verification failed. No conclusions were exported.");
        }

        internal static List<AccountConclusion> Read(Excel.Workbook workbook, Excel.ListObject table)
        {
            var result = new List<AccountConclusion>();
            Excel.Range body = table.DataBodyRange;
            if (body == null) return result;
            EnsureFormulas(table);
            // Calculate only the index, including when Excel was already in manual mode.
            body.Calculate();
            object values = body.Value2;
            int count = body.Rows.Count;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var names = GetGlobalNames(workbook);
            for (int i = 1; i <= count; i++)
            {
                string account = AccountConclusionTransfer.Normalize(AccountConclusionTransfer.ValueAt(values, i, 1));
                if (!seen.Add(account)) throw new InvalidOperationException("Duplicate indexed account " + account);
                names.TryGetValue(NamePrefix + account, out Excel.Name named);
                Excel.Range sourceCell;
                try { sourceCell = named?.RefersToRange; }
                catch (COMException) { sourceCell = null; }
                if (sourceCell == null || sourceCell.Count != 1)
                    throw new InvalidOperationException("Broken conclusion reference for " + account + ". Run Create missing account sheets to rebuild the index.");
                Excel.Worksheet sourceSheet = (Excel.Worksheet)sourceCell.Parent;
                Excel.Range local;
                try { local = sourceSheet.Names.Item("'" + sourceSheet.Name.Replace("'", "''") + "'!_AuditConclusion").RefersToRange; }
                catch (COMException) { local = null; }
                if (local == null || local.Address != sourceCell.Address || ((Excel.Worksheet)local.Parent).Name != sourceSheet.Name)
                    throw new InvalidOperationException("Broken local conclusion name for " + account + ". Run Create missing account sheets to rebuild it.");
                object value = AccountConclusionTransfer.ValueAt(values, i, 2);
                if (value is ErrorWrapper || value is int)
                    throw new InvalidOperationException("The conclusion contains an Excel error for account " + account);
                // Resolve the live name: worksheet renames must not depend on cached CELL results.
                result.Add(new AccountConclusion { Account = account, Text = Convert.ToString(value, CultureInfo.CurrentCulture),
                    Sheet = ((Excel.Worksheet)sourceCell.Parent).Name, Cell = "_AuditConclusion" });
            }
            return result;
        }

        internal static Excel.Worksheet FindWorksheet(Excel.Workbook workbook, string name)
        {
            // An absent optional worksheet is normal during first-time migration.
            foreach (Excel.Worksheet sheet in workbook.Worksheets)
                if (string.Equals(sheet.Name, name, StringComparison.OrdinalIgnoreCase)) return sheet;
            return null;
        }

        private static Dictionary<string, Excel.Name> GetGlobalNames(Excel.Workbook workbook)
        {
            // Read once per operation, rather than throwing for each not-yet-created name
            // or enumerating the collection again for every account.
            var result = new Dictionary<string, Excel.Name>(StringComparer.OrdinalIgnoreCase);
            foreach (Excel.Name name in workbook.Names)
            {
                string key = name.Name;
                if (key.StartsWith(NamePrefix, StringComparison.OrdinalIgnoreCase)) result[key] = name;
            }
            return result;
        }
    }
    internal sealed class AccountConclusionCalculationScope : IDisposable
    {
        private readonly Excel.Application app;
        private readonly Excel.XlCalculation calculation;
        private readonly bool autoFill;
        internal AccountConclusionCalculationScope(Excel.Application application)
        {
            app = application;
            calculation = app.Calculation;
            autoFill = app.AutoCorrect.AutoFillFormulasInLists;
            try
            {
                app.Calculation = Excel.XlCalculation.xlCalculationManual;
                app.AutoCorrect.AutoFillFormulasInLists = false;
            }
            catch { Dispose(); throw; }
        }
        public void Dispose()
        {
            try { app.AutoCorrect.AutoFillFormulasInLists = autoFill; }
            finally { app.Calculation = calculation; }
        }
    }
}
