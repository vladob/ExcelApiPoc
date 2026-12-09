using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Excel = Microsoft.Office.Interop.Excel;

namespace ExcelApiPoc.AddIn.Services
{
    internal static class AccountConclusionExporter
    {
        public static bool CanExport(Excel.Workbook workbook)
        {
            return workbook != null && AuditWorkbookIdentity.IsAuditWorkbook(workbook)
                && !string.IsNullOrEmpty(workbook.Path) && File.Exists(workbook.FullName);
        }

        public static void Export(Excel.Workbook source)
        {
            if (!CanExport(source)) throw new InvalidOperationException("Save the audit workbook to a local or network folder first.");
            // User time in the picker is excluded from all operation timings.
            string folder = Path.GetFullPath(source.Path);
            string destination;
            using (var picker = new OpenFileDialog
            {
                Title = "Select the legacy workbook in the audit workbook folder",
                InitialDirectory = folder,
                Filter = "Excel workbooks|*.xlsm;*.xlsx;*.xlsb;*.xls",
                CheckFileExists = true, Multiselect = false, RestoreDirectory = true
            })
            {
                if (picker.ShowDialog() != DialogResult.OK) return;
                destination = Path.GetFullPath(picker.FileName);
            }
            if (!string.Equals(Path.GetDirectoryName(destination), folder, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Select a workbook in the same folder as the audit workbook.");
            if (string.Equals(destination, Path.GetFullPath(source.FullName), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Select the legacy workbook, not the source audit workbook.");

            var timing = new Timings();
            Excel.Application app = source.Application;
            List<AccountConclusion> matched = null;
            string[] missing = null;
            Excel.Workbook target = null;
            Excel.Worksheet targetSheet = null;
            bool writing = false;
            AccountConclusionUpgrade.Plan upgrade = null;
            try
            {
                using (new ExcelApplicationStateScope(app))
                using (new AccountConclusionCalculationScope(app))
                {
                    foreach (Excel.Workbook candidate in app.Workbooks)
                        if (string.Equals(candidate.FullName, destination, StringComparison.OrdinalIgnoreCase)) target = candidate;
                    if (target == null)
                    {
                        dynamic automation = app;
                        int security = (int)automation.AutomationSecurity;
                        try
                        {
                            automation.AutomationSecurity = 3; // msoAutomationSecurityForceDisable
                            target = app.Workbooks.Open(destination, UpdateLinks: 0, ReadOnly: false);
                        }
                        finally { automation.AutomationSecurity = security; }
                    }
                    timing.Mark("Open destination");
                    if (target.ReadOnly) throw new InvalidOperationException("The destination workbook is read-only.");
                    upgrade = AccountConclusionUpgrade.Inspect(source, target);
                    timing.Mark("Check workbook compatibility");
                    if (!upgrade.ApproveAndApply(timing.Pause, timing.Resume)) return;
                    timing.Mark("Upgrade workbooks");
                    Excel.ListObject index = AccountConclusionIndex.Find(source);
                    if (index == null)
                    {
                        AccountConclusionIndex.Rebuild(source);
                        index = AccountConclusionIndex.Find(source);
                    }
                    AccountConclusionIndex.EnsureFormulas(index);
                    timing.Mark("Prepare/repair index");
                    // Refresh dirty precedents too, including conclusions entered as formulas in manual mode.
                    app.Calculate();
                    timing.Mark("Calculate source dependencies (open workbooks)");
                    var conclusions = AccountConclusionIndex.Read(source, index);
                    if (conclusions.Count == 0) throw new InvalidOperationException("No account conclusions found. Create account sheets first.");
                    timing.Mark("Calculate/read source");

                    Excel.ListObject table = FindTarget(target);
                    if (table == null) throw new InvalidOperationException("The destination must contain an Excel table named AuditAccountConclusions.");
                    targetSheet = (Excel.Worksheet)table.Parent;
                    if (targetSheet.ProtectContents) throw new InvalidOperationException("Unprotect the conclusions worksheet before exporting.");
                    var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    foreach (Excel.ListColumn column in table.ListColumns) columns.Add(column.Name, column.Index);
                    foreach (string name in new[] { "AccountCode", "Conclusion", "SourceWorkbook", "SourceWorksheet", "SourceCell", "SourceLink" })
                        if (!columns.ContainsKey(name)) throw new InvalidOperationException("Missing destination column: " + name);
                    var rows = new Dictionary<string, int>(StringComparer.Ordinal);
                    int count = table.ListRows.Count;
                    object codes = table.ListColumns[columns["AccountCode"]].DataBodyRange?.Value2;
                    for (int i = 1; i <= count; i++)
                    {
                        string code = AccountConclusionTransfer.Normalize(AccountConclusionTransfer.ValueAt(codes, i, 1));
                        if (rows.ContainsKey(code)) throw new InvalidOperationException("Duplicate destination account: " + code);
                        rows.Add(code, i);
                    }
                    missing = conclusions.Where(x => !rows.ContainsKey(x.Account)).Select(x => x.Account).ToArray();
                    matched = conclusions.Where(x => rows.ContainsKey(x.Account)).ToList();
                    var byRow = matched.ToDictionary(x => rows[x.Account]);
                    timing.Mark("Find/validate/match destination");

                    writing = matched.Count > 0;
                    Excel.Range body = table.DataBodyRange;
                    string sourceFile = source.Name;
                    foreach (int[] run in AccountConclusionTransfer.Runs(byRow.Keys))
                    {
                        int length = run[1] - run[0] + 1;
                        foreach (string field in new[] { "Conclusion", "SourceWorkbook", "SourceWorksheet", "SourceCell" })
                        {
                            var data = new object[length, 1];
                            for (int i = 0; i < length; i++)
                            {
                                AccountConclusion value = byRow[run[0] + i];
                                data[i, 0] = field == "Conclusion" ? value.Text : field == "SourceWorkbook" ? sourceFile
                                    : field == "SourceWorksheet" ? value.Sheet : value.Cell;
                            }
                            Excel.Range range = targetSheet.Range[body.Cells[run[0], columns[field]], body.Cells[run[1], columns[field]]];
                            range.NumberFormat = "@";
                            range.Value2 = data;
                        }
                    }
                    timing.Mark("Write values");
                    foreach (var pair in byRow)
                    {
                        Excel.Range link = (Excel.Range)body.Cells[pair.Key, columns["SourceLink"]];
                        link.Hyperlinks.Delete();
                        link.ClearContents();
                        targetSheet.Hyperlinks.Add(link, sourceFile,
                            "'" + pair.Value.Sheet.Replace("'", "''") + "'!" + pair.Value.Cell,
                            TextToDisplay: "Otvoriť zdroj");
                    }
                    timing.Mark("Update hyperlinks");
                    // Excel resolves cross-sheet dependencies in one dirty calculation pass.
                    // This includes other open workbooks, and is measured explicitly.
                    AccountConclusionUpgrade.RecordSuccessfulExport(upgrade);
                    if (matched.Count > 0) app.Calculate();
                    timing.Mark("Calculate destination dependencies (open workbooks)");
                }
                timing.Mark("Restore Excel settings");
            }
            catch (Exception exception)
            {
                timing.Mark("Stopped");
                throw new InvalidOperationException(((writing || upgrade?.Changed == true) ? "Export stopped; one or both workbooks may contain partial changes. Review them before saving. " : "Export stopped before destination writes. ")
                    + exception.Message + "\n\n" + (upgrade?.Report ?? "") + "\n\n" + timing, exception);
            }
            target.Activate();
            targetSheet.Activate();
            MessageBox.Show(matched.Count + " account conclusion(s) transferred, including " + matched.Count(x => string.IsNullOrWhiteSpace(x.Text))
                + " blank conclusion(s). Other accounts were unchanged. Save both workbooks to retain the source index and links."
                + (missing.Length == 0 ? "" : "\n\nSkipped accounts missing from AuditAccountConclusions (" + missing.Length + "): " + string.Join(", ", missing))
                + (string.IsNullOrEmpty(upgrade?.Report) ? "" : "\n\nWorkbook preparation:\n" + upgrade.Report)
                + "\n\n" + timing, "Account conclusions", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        internal static Excel.ListObject FindTarget(Excel.Workbook workbook)
        {
            Excel.Worksheet preferred = AccountConclusionIndex.FindWorksheet(workbook, "ZaveryUctov");
            if (preferred != null)
                foreach (Excel.ListObject item in preferred.ListObjects)
                    if (string.Equals(item.Name, "AuditAccountConclusions", StringComparison.OrdinalIgnoreCase)) return item;
            // Preserve compatibility with a destination whose worksheet was renamed.
            foreach (Excel.Worksheet sheet in workbook.Worksheets)
                foreach (Excel.ListObject item in sheet.ListObjects)
                    if (string.Equals(item.Name, "AuditAccountConclusions", StringComparison.OrdinalIgnoreCase)) return item;
            return null;
        }

        private sealed class Timings
        {
            private readonly Stopwatch watch = Stopwatch.StartNew();
            private readonly List<string> stages = new List<string>();
            private double previous;
            internal void Pause() => watch.Stop();
            internal void Resume() => watch.Start();
            internal void Mark(string name)
            {
                double now = watch.Elapsed.TotalSeconds;
                stages.Add(name + ": " + (now - previous).ToString("0.000") + " s");
                previous = now;
            }
            public override string ToString() => "Timings (excluding file selection and upgrade confirmation):\n" + string.Join("\n", stages)
                + "\nTotal: " + previous.ToString("0.000") + " s";
        }

    }
}
