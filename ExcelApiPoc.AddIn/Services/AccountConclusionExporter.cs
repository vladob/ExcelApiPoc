using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Excel = Microsoft.Office.Interop.Excel;

namespace ExcelApiPoc.AddIn.Services
{
    internal static class AccountConclusionExporter
    {
        private sealed class Conclusion
        {
            public string Account, Text, Sheet, Cell;
        }

        public static bool CanExport(Excel.Workbook workbook)
        {
            return workbook != null && AuditWorkbookIdentity.IsAuditWorkbook(workbook)
                && !string.IsNullOrEmpty(workbook.Path) && File.Exists(workbook.FullName);
        }

        public static void Export(Excel.Workbook source)
        {
            if (!CanExport(source)) throw new InvalidOperationException("Save the audit workbook to a local or network folder first.");
            var conclusions = Read(source);
            if (conclusions.Count == 0) throw new InvalidOperationException("No account conclusions found. Create account sheets with a Zaver row first.");
            string folder = Path.GetFullPath(source.Path);
            string destination;
            using (var picker = new OpenFileDialog
            {
                Title = "Select the legacy workbook in the audit workbook folder",
                InitialDirectory = folder,
                Filter = "Excel workbooks|*.xlsm;*.xlsx;*.xlsb;*.xls",
                CheckFileExists = true,
                Multiselect = false,
                RestoreDirectory = true
            })
            {
                if (picker.ShowDialog() != DialogResult.OK) return;
                destination = Path.GetFullPath(picker.FileName);
            }
            if (!string.Equals(Path.GetDirectoryName(destination), folder, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Select a workbook in the same folder as the audit workbook.");
            if (string.Equals(destination, Path.GetFullPath(source.FullName), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Select the legacy workbook, not the source audit workbook.");

            Excel.Application app = source.Application;
            Excel.Workbook target = null;
            foreach (Excel.Workbook candidate in app.Workbooks)
                if (string.Equals(candidate.FullName, destination, StringComparison.OrdinalIgnoreCase)) target = candidate;
            if (target == null)
            {
                // Late binding avoids a separate Office-core PIA dependency.
                dynamic automation = app;
                int security = (int)automation.AutomationSecurity;
                bool events = app.EnableEvents;
                try
                {
                    automation.AutomationSecurity = 3; // msoAutomationSecurityForceDisable
                    app.EnableEvents = false;
                    target = app.Workbooks.Open(destination, UpdateLinks: 0, ReadOnly: false);
                }
                finally { automation.AutomationSecurity = security; app.EnableEvents = events; }
            }
            if (target.ReadOnly) throw new InvalidOperationException("The destination workbook is read-only.");
            Excel.ListObject table = null;
            foreach (Excel.Worksheet sheet in target.Worksheets)
                foreach (Excel.ListObject item in sheet.ListObjects)
                    if (string.Equals(item.Name, "AuditAccountConclusions", StringComparison.OrdinalIgnoreCase)) table = item;
            if (table == null) throw new InvalidOperationException("The destination must contain an Excel table named AuditAccountConclusions.");
            if (((Excel.Worksheet)table.Parent).ProtectContents)
                throw new InvalidOperationException("Unprotect the conclusions worksheet before exporting.");
            var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (Excel.ListColumn column in table.ListColumns) columns.Add(column.Name, column.Index);
            foreach (string name in new[] { "AccountCode", "Conclusion", "SourceWorkbook", "SourceWorksheet", "SourceCell", "SourceLink" })
                if (!columns.ContainsKey(name)) throw new InvalidOperationException("Missing destination column: " + name);
            var rows = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 1; i <= table.ListRows.Count; i++)
            {
                string code = Normalize(((Excel.Range)table.DataBodyRange.Cells[i, columns["AccountCode"]]).Value2);
                if (rows.ContainsKey(code)) throw new InvalidOperationException("Duplicate destination account: " + code);
                rows.Add(code, i);
            }
            string[] missing = conclusions.Where(x => !rows.ContainsKey(x.Account)).Select(x => x.Account).ToArray();
            var matched = conclusions.Where(x => rows.ContainsKey(x.Account)).ToList();

            // Validate everything before changing cells. Leave the destination open for review and save.
            bool oldEvents = app.EnableEvents;
            bool oldAutoFill = app.AutoCorrect.AutoFillFormulasInLists;
            try
            {
                app.EnableEvents = false;
                app.AutoCorrect.AutoFillFormulasInLists = false;
                foreach (Conclusion value in matched)
                {
                    int row = rows[value.Account];
                    Write(table, row, columns["Conclusion"], value.Text);
                    Write(table, row, columns["SourceWorkbook"], source.Name);
                    Write(table, row, columns["SourceWorksheet"], value.Sheet);
                    Write(table, row, columns["SourceCell"], value.Cell);
                    Excel.Range link = (Excel.Range)table.DataBodyRange.Cells[row, columns["SourceLink"]];
                    link.Hyperlinks.Delete();
                    link.ClearContents();
                    ((Excel.Worksheet)table.Parent).Hyperlinks.Add(link, source.Name,
                        "'" + value.Sheet.Replace("'", "''") + "'!" + value.Cell,
                        TextToDisplay: "Otvoriť zdroj");
                }
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException("Export stopped and the destination may contain partial changes. Review it before saving. " + exception.Message, exception);
            }
            finally { app.EnableEvents = oldEvents; app.AutoCorrect.AutoFillFormulasInLists = oldAutoFill; }
            target.Activate();
            ((Excel.Worksheet)table.Parent).Activate();
            MessageBox.Show(matched.Count + " account conclusion(s) transferred, including " + matched.Count(x => string.IsNullOrWhiteSpace(x.Text))
                + " blank conclusion(s). Other accounts were unchanged. Review and save the destination workbook. Save the source workbook too if you edited its conclusions."
                + (missing.Length == 0 ? string.Empty : "\n\nSkipped accounts missing from AuditAccountConclusions (" + missing.Length + "): " + string.Join(", ", missing)),
                "Account conclusions", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static List<Conclusion> Read(Excel.Workbook source)
        {
            var result = new List<Conclusion>();
            foreach (Excel.Worksheet sheet in source.Worksheets)
            {
                foreach (Excel.ListObject table in sheet.ListObjects)
                {
                    if (!table.Name.StartsWith("AccountDetail_", StringComparison.OrdinalIgnoreCase)) continue;
                    string account = Normalize(table.Name.Substring("AccountDetail_".Length));
                    int start = table.Range.Row + table.Range.Rows.Count;
                    int end = sheet.UsedRange.Row + sheet.UsedRange.Rows.Count - 1;
                    int found = 0;
                    for (int row = start; row <= end; row++)
                    {
                        // Value2 is dynamic. Cast to object so a blank cell uses the null-safe
                        // Convert.ToString(object, provider) overload rather than string.Trim on null.
                        object labelValue = ((Excel.Range)sheet.Cells[row, 1]).Value2;
                        string label = (Convert.ToString(labelValue, CultureInfo.InvariantCulture) ?? string.Empty).Trim();
                        if (!string.Equals(label, "Zaver", StringComparison.OrdinalIgnoreCase)
                            && !string.Equals(label, "Záver", StringComparison.OrdinalIgnoreCase)) continue;
                        if (found != 0) throw new InvalidOperationException("Multiple Zaver rows on sheet " + sheet.Name);
                        found = row;
                    }
                    if (found == 0) throw new InvalidOperationException("Missing Zaver row on account sheet " + sheet.Name + ". Add the label in column A below the four assessment rows and enter the conclusion in column D.");
                    object text = ((Excel.Range)sheet.Cells[found, 4]).Value2;
                    if (text != null && source.Application.WorksheetFunction.IsError(text)) throw new InvalidOperationException("The conclusion contains an Excel error on sheet " + sheet.Name);
                    if (result.Any(x => x.Account == account)) throw new InvalidOperationException("Duplicate source account " + account);
                    result.Add(new Conclusion { Account = account, Text = Convert.ToString(text, CultureInfo.CurrentCulture), Sheet = sheet.Name, Cell = "D" + found });
                }
            }
            return result;
        }

        private static string Normalize(object value)
        {
            string code = Convert.ToString(value, CultureInfo.InvariantCulture).Trim();
            if (code.Length < 1 || code.Length > 3 || code.Any(c => c < '0' || c > '9'))
                throw new InvalidOperationException("Invalid synthetic account code: " + code);
            return code.PadLeft(3, '0');
        }

        private static void Write(Excel.ListObject table, int row, int column, string value)
        {
            Excel.Range cell = (Excel.Range)table.DataBodyRange.Cells[row, column];
            cell.NumberFormat = "@";
            cell.Value2 = value;
        }
    }
}
