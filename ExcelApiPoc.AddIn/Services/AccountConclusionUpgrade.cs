using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Excel = Microsoft.Office.Interop.Excel;

namespace ExcelApiPoc.AddIn.Services
{
    // Inspection is read-only. All mutations follow the single approval and successful backups.
    internal static class AccountConclusionUpgrade
    {
        private const string SourceVersion = "_AuditConclusionSourceVersion";
        private const string TargetVersion = "_AuditConclusionTargetVersion";
        private static readonly string[] Headers = { "AccountCode", "AccountName", "Conclusion", "SourceWorkbook", "SourceWorksheet", "SourceCell", "SourceLink" };
        private sealed class Section
        {
            internal Excel.Range Comment, Link;
            internal int Row;
        }
        internal sealed class Plan
        {
            internal Excel.Workbook Source, Target;
            internal bool UpgradeSource, UpgradeTarget;
            internal Excel.ListObject Table;
            private readonly List<Section> sections = new List<Section>();
            internal readonly SortedSet<string> Accounts = new SortedSet<string>(StringComparer.Ordinal);
            internal int Replaced;
            internal string Report = "";
            internal bool Changed;
            internal bool Required => UpgradeSource || UpgradeTarget;

            internal void InspectDestination()
            {
                foreach (Excel.Worksheet sheet in Target.Worksheets)
                {
                    if (sheet.Visible != Excel.XlSheetVisibility.xlSheetVisible) continue;
                    Excel.Range column = (Excel.Range)sheet.Columns[1];
                    Excel.Range marker = column.Find("Stanovenie náhodného výberu vzorky z denníka", LookIn: Excel.XlFindLookIn.xlValues,
                        LookAt: Excel.XlLookAt.xlPart, SearchOrder: Excel.XlSearchOrder.xlByRows,
                        SearchDirection: Excel.XlSearchDirection.xlNext, MatchCase: false, SearchFormat: false);
                    if (marker == null) continue;
                    int last = sheet.UsedRange.Row + sheet.UsedRange.Rows.Count - 1;
                    if (last <= marker.Row) continue;
                    Excel.Range validation;
                    try { validation = sheet.Cells.SpecialCells(Excel.XlCellType.xlCellTypeAllValidation); }
                    catch (COMException) { continue; }
                    Excel.Range candidates = Target.Application.Intersect(validation, sheet.Range["A" + (marker.Row + 1) + ":A" + last]);
                    if (candidates == null) continue;
                    var seen = new HashSet<int>();
                    foreach (Excel.Range cell in candidates.Cells)
                    {
                        if (!seen.Add(cell.Row) || cell.Validation.Type != (int)Excel.XlDVType.xlValidateList) continue;
                        var codes = ReadAccounts(sheet, Convert.ToString(cell.Validation.Formula1));
                        if (codes.Count == 0) throw new InvalidOperationException("No account codes in dropdown " + sheet.Name + "!" + cell.Address);
                        foreach (string code in codes) Accounts.Add(code);
                        Excel.Range comment = (Excel.Range)sheet.Cells[cell.Row + 1, 3];
                        Excel.Range link = (Excel.Range)sheet.Cells[cell.Row + 1, 1];
                        CheckAnchor(comment); CheckAnchor(link);
                        if (link.MergeArea.Column + link.MergeArea.Columns.Count > 3)
                            throw new InvalidOperationException("Overlapping link/comment cells on " + sheet.Name + " row " + (cell.Row + 1));
                        sections.Add(new Section { Comment = comment, Link = link, Row = cell.Row });
                    }
                }
                if (sections.Count == 0) throw new InvalidOperationException("No supported account dropdown sections were found below the legacy marker sentence.");
                bool columns = HasColumns(Table);
                var existing = columns ? ReadCodes(Table) : new HashSet<string>();
                bool formulas = sections.All(x => IsConclusionFormula(Convert.ToString((object)x.Comment.Formula))
                    && IsLinkFormula(Convert.ToString((object)x.Link.Formula)));
                UpgradeTarget = !columns || !formulas || Accounts.Any(x => !existing.Contains(x));
                if (!UpgradeTarget) return; // Adopt a fully prepared pre-version workbook.
                if (Target.ProtectStructure) throw new InvalidOperationException("Unprotect the destination workbook structure before upgrading.");
                foreach (Section section in sections)
                {
                    if (((Excel.Worksheet)section.Comment.Parent).ProtectContents)
                        throw new InvalidOperationException("Unprotect destination sheet " + ((Excel.Worksheet)section.Comment.Parent).Name + " before upgrading.");
                    if (!IsConclusionFormula(Convert.ToString((object)section.Comment.Formula)) && Occupied(section.Comment)) Replaced++;
                    if (!IsLinkFormula(Convert.ToString((object)section.Link.Formula)) && Occupied(section.Link)) Replaced++;
                }
                if (Table == null)
                {
                    var sheet = AccountConclusionIndex.FindWorksheet(Target, "ZaveryUctov");
                    if (sheet != null && (sheet.ProtectContents || Target.Application.WorksheetFunction.CountA(sheet.UsedRange) != 0 || sheet.ListObjects.Count != 0))
                        throw new InvalidOperationException("ZaveryUctov already contains unrelated content. No automatic upgrade was performed.");
                }
                else
                {
                    if (((Excel.Worksheet)Table.Parent).ProtectContents) throw new InvalidOperationException("Unprotect the destination conclusions table first.");
                    // Validate existing keys even if optional columns are missing.
                    if (!Table.ListColumns.Cast<Excel.ListColumn>().Any(c => c.Name == "AccountCode"))
                        throw new InvalidOperationException("Existing AuditAccountConclusions has no AccountCode column; cannot safely identify its data.");
                    ReadCodes(Table);
                    int missing = Headers.Count(h => !Table.ListColumns.Cast<Excel.ListColumn>().Any(c => c.Name == h));
                    if (missing > 0)
                    {
                        Excel.Range adjacent = Table.Range.Offset[0, Table.Range.Columns.Count].Resize[Table.Range.Rows.Count, missing];
                        if (Target.Application.WorksheetFunction.CountA(adjacent) != 0)
                            throw new InvalidOperationException("Cells beside AuditAccountConclusions are occupied; cannot add required columns safely.");
                    }
                }
            }

            internal bool ApproveAndApply(Action pause, Action resume)
            {
                if (!Required) return true;
                string message = "Workbook upgrade required before conclusion export.\n\n"
                    + (UpgradeSource ? Source.Name + ": prepare Zaver rows, conclusion names and the hidden index. Existing source conclusions are preserved.\n\n" : "")
                    + (UpgradeTarget ? Target.Name + ": prepare the conclusions table and " + sections.Count + " lookup/link pairs.\n"
                        + Replaced + " populated comment/link cells will be replaced; their current contents will be lost from the working copy.\n\n" : "")
                    + "Backup copies will be created before any upgrade. Continue with upgrade and export?";
                DialogResult answer;
                pause();
                try { answer = MessageBox.Show(message, "Account conclusions — workbook upgrade", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2); }
                finally { resume(); }
                if (answer != DialogResult.Yes) return false;
                // Complete ALL required backups before mutating either workbook.
                Report = "Backups:";
                if (UpgradeSource) Report += "\n" + Backup(Source);
                if (UpgradeTarget) Report += "\n" + Backup(Target);
                Changed = true;
                if (UpgradeSource) { AccountConclusionIndex.Rebuild(Source); Report += "\nSource: conclusion integration prepared."; }
                if (UpgradeTarget) { ApplyDestination(); Report += "\nDestination: table prepared; " + sections.Count + " lookup/link pairs installed; " + Replaced + " populated cells replaced."; }
                Stamp(Source, SourceVersion); Stamp(Target, TargetVersion);
                return true;
            }

            private void ApplyDestination()
            {
                if (Table == null)
                {
                    Excel.Worksheet sheet = AccountConclusionIndex.FindWorksheet(Target, "ZaveryUctov");
                    if (sheet == null) { sheet = (Excel.Worksheet)Target.Worksheets.Add(After: Target.Worksheets[Target.Worksheets.Count]); sheet.Name = "ZaveryUctov"; }
                    var headers = new object[1, Headers.Length];
                    for (int i = 0; i < Headers.Length; i++) headers[0, i] = Headers[i];
                    sheet.Range["A1:G1"].Value2 = headers;
                    // Populate the ordinary range first; never create/delete a placeholder ListRow.
                    var initialCodes = new object[Accounts.Count, 1];
                    int initialRow = 0;
                    foreach (string account in Accounts) initialCodes[initialRow++, 0] = account;
                    Excel.Range initialRange = sheet.Range["A2:A" + (Accounts.Count + 1)];
                    initialRange.NumberFormat = "@";
                    initialRange.Value2 = initialCodes;
                    Table = sheet.ListObjects.Add(Excel.XlListObjectSourceType.xlSrcRange, sheet.Range["A1:G" + (Accounts.Count + 1)], Type.Missing, Excel.XlYesNoGuess.xlYes, Type.Missing);
                    Table.Name = "AuditAccountConclusions";
                }
                foreach (string header in Headers)
                    if (!Table.ListColumns.Cast<Excel.ListColumn>().Any(c => c.Name == header)) Table.ListColumns.Add().Name = header;
                var existing = ReadCodes(Table);
                string[] missing = Accounts.Where(x => !existing.Contains(x)).ToArray();
                if (missing.Length > 0)
                {
                    // Grow once, then write codes in bulk: avoid ListRows.Add/auto-expansion interactions.
                    Excel.Range below = Table.Range.Offset[Table.Range.Rows.Count, 0].Resize[missing.Length, Table.Range.Columns.Count];
                    if (Target.Application.WorksheetFunction.CountA(below) != 0)
                        throw new InvalidOperationException("Occupied cells below AuditAccountConclusions prevent adding accounts safely.");
                    if (Table.ShowTotals) throw new InvalidOperationException("Turn off the conclusions table totals row before adding accounts.");
                    int oldRows = Table.ListRows.Count;
                    Table.Resize(Table.Range.Resize[Table.Range.Rows.Count + missing.Length, Table.Range.Columns.Count]);
                    var codes = new object[missing.Length, 1];
                    for (int i = 0; i < missing.Length; i++) codes[i, 0] = missing[i];
                    Excel.Range keys = Table.ListColumns["AccountCode"].DataBodyRange;
                    Excel.Range appended = keys.Offset[oldRows, 0].Resize[missing.Length, 1];
                    appended.NumberFormat = "@";
                    appended.Value2 = codes;
                }
                foreach (Section section in sections)
                {
                    // Formula2 uses invariant English function names, regardless of UI language.
                    dynamic comment = section.Comment; dynamic link = section.Link;
                    if (!IsConclusionFormula(Convert.ToString((object)section.Comment.Formula)))
                    {
                        section.Comment.NumberFormat = "General";
                        comment.Formula2 = AccountConclusionTransfer.ConclusionFormula(section.Row);
                    }
                    if (!IsLinkFormula(Convert.ToString((object)section.Link.Formula)))
                    {
                        section.Link.NumberFormat = "General";
                        link.Formula2 = AccountConclusionTransfer.LinkFormula(section.Row);
                    }
                }
                var finalCodes = ReadCodes(Table);
                if (!HasColumns(Table) || Accounts.Any(x => !finalCodes.Contains(x))
                    || sections.Any(x => !IsConclusionFormula(Convert.ToString((object)x.Comment.Formula)) || !IsLinkFormula(Convert.ToString((object)x.Link.Formula))))
                    throw new InvalidOperationException("Destination upgrade verification failed.");
            }
        }

        internal static Plan Inspect(Excel.Workbook source, Excel.Workbook target)
        {
            if (source.ReadOnly || target.ReadOnly) throw new InvalidOperationException("Both workbooks must be writable.");
            var plan = new Plan { Source = source, Target = target, Table = AccountConclusionExporter.FindTarget(target) };
            Excel.ListObject index = AccountConclusionIndex.Find(source, validate: false);
            plan.UpgradeSource = index == null || index.ListColumns.Count != 4;
            if (!plan.UpgradeSource)
            {
                string[] expected = { "AccountCode", "Conclusion", "SourceWorksheet", "SourceCell" };
                plan.UpgradeSource = expected.Where((h, i) => index.ListColumns[i + 1].Name != h).Any();
            }
            if (!plan.UpgradeSource)
            {
                var names = new HashSet<string>(source.Names.Cast<Excel.Name>().Select(n => n.Name), StringComparer.OrdinalIgnoreCase);
                if (names.Count(n => n.EndsWith("!_AuditConclusion", StringComparison.OrdinalIgnoreCase)) < index.ListRows.Count)
                    plan.UpgradeSource = true;
                object codes = index.ListColumns[1].DataBodyRange?.Value2;
                for (int i = 1; i <= index.ListRows.Count; i++)
                {
                    string code = AccountConclusionTransfer.Normalize(AccountConclusionTransfer.ValueAt(codes, i, 1));
                    if (!names.Contains(AccountConclusionIndex.NamePrefix + code)) plan.UpgradeSource = true;
                }
                // Older workbooks are inspected once for missing account rows in the index.
                if (!IsCurrent(source, SourceVersion))
                {
                    int accounts = 0;
                    foreach (Excel.Worksheet sheet in source.Worksheets)
                        foreach (Excel.ListObject table in sheet.ListObjects)
                            if (table.Name.StartsWith("AccountDetail_", StringComparison.OrdinalIgnoreCase)) accounts++;
                    if (accounts != index.ListRows.Count) plan.UpgradeSource = true;
                }
            }
            if (plan.UpgradeSource && source.ProtectStructure) throw new InvalidOperationException("Unprotect the source workbook structure before upgrading.");
            if (!IsCurrent(target, TargetVersion) || !HasColumns(plan.Table)) plan.InspectDestination();
            return plan;
        }

        internal static void RecordSuccessfulExport(Plan plan)
        { Stamp(plan.Source, SourceVersion); Stamp(plan.Target, TargetVersion); }
        private static bool IsCurrent(Excel.Workbook workbook, string key)
        {
            foreach (Excel.Name name in workbook.Names) if (name.Name == key) return Convert.ToString(name.RefersTo) == "=1";
            return false;
        }
        private static void Stamp(Excel.Workbook workbook, string key)
        { if (!IsCurrent(workbook, key)) workbook.Names.Add(Name: key, RefersTo: "=1", Visible: false); }
        private static string Backup(Excel.Workbook workbook)
        {
            string path = Path.Combine(workbook.Path, Path.GetFileNameWithoutExtension(workbook.Name)
                + ".before-conclusion-upgrade-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0, 8) + Path.GetExtension(workbook.Name));
            workbook.SaveCopyAs(path);
            if (!File.Exists(path)) throw new IOException("Backup was not created: " + path);
            return path;
        }
        private static bool HasColumns(Excel.ListObject table) => table != null && Headers.All(h => table.ListColumns.Cast<Excel.ListColumn>().Any(c => c.Name == h));
        private static HashSet<string> ReadCodes(Excel.ListObject table)
        {
            return new HashSet<string>(AccountConclusionTransfer.DestinationRows(
                (object)table.DataBodyRange?.Value2, (object)table.DataBodyRange?.Formula,
                table.ListRows.Count, table.ListColumns.Count, table.ListColumns["AccountCode"].Index).Keys,
                StringComparer.Ordinal);
        }
        private static void CheckAnchor(Excel.Range cell)
        {
            if (cell.MergeArea.Row != cell.Row || cell.MergeArea.Column != cell.Column)
                throw new InvalidOperationException("Unexpected merged-cell layout at " + ((Excel.Worksheet)cell.Parent).Name + "!" + cell.Address);
        }
        private static bool Occupied(Excel.Range cell) => Convert.ToBoolean(cell.HasFormula) || !string.IsNullOrEmpty(Convert.ToString((object)cell.Value2));
        private static bool IsConclusionFormula(string formula) => formula != null && formula.StartsWith("=") && formula.IndexOf("XLOOKUP", StringComparison.OrdinalIgnoreCase) >= 0 && formula.Contains("AuditAccountConclusions[Conclusion]");
        private static bool IsLinkFormula(string formula) => formula != null && formula.StartsWith("=") && formula.IndexOf("HYPERLINK", StringComparison.OrdinalIgnoreCase) >= 0 && formula.Contains("AuditAccountConclusions[SourceCell]");
        private static List<string> ReadAccounts(Excel.Worksheet sheet, string formula)
        {
            object values;
            if (formula.StartsWith("=") || formula.Contains("$"))
            {
                values = sheet.Evaluate(formula);
                if (values is Excel.Range range) values = range.Value2;
            }
            else values = formula.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            var result = new List<string>();
            if (values is Array array)
            {
                foreach (object value in array) if (!string.IsNullOrWhiteSpace(Convert.ToString(value))) result.Add(AccountConclusionTransfer.Normalize(value));
            }
            else if (!string.IsNullOrWhiteSpace(Convert.ToString(values))) result.Add(AccountConclusionTransfer.Normalize(values));
            return result.Distinct().ToList();
        }
    }
}
