using System;
using System.Collections.Generic;
using Excel = Microsoft.Office.Interop.Excel;

namespace ExcelApiPoc.AddIn.Services
{
    internal static class RoboticAuditWorksheetWriter
    {
        internal const string WorksheetName = "Dokumenty RA";

        private static readonly Dictionary<string, string> StepNames = new Dictionary<string, string>
        {
            { "1", "Zmluvná dokumentácia" },
            { "2", "Povinná dokumentácia" },
            { "3", "Informácie pre prípravu spisu" },
            { "4", "Údaje potrebné pre výkon auditu" },
            { "5", "Doplňujúca dokumentácia" },
            { "6", "Doplňujúce údaje pre výkon auditu" },
            { "7", "Doplňujúce údaje pre výkon auditu" },
            { "7a", "Kontrola kvality zákazky" },
            { "8", "Finalizácia auditu" },
            { "9", "Uzatvorenie auditu" }
        };

        // This is intentionally a preview until the RA URL contract is agreed.
        // Reopening never clears or replaces any existing worksheet.
        public static Excel.Worksheet CreateOrOpenPreview(Excel.Workbook workbook)
        {
            if (workbook == null) throw new ArgumentNullException(nameof(workbook));
            foreach (Excel.Worksheet existing in workbook.Worksheets)
            {
                if (string.Equals(existing.Name, WorksheetName, StringComparison.OrdinalIgnoreCase))
                {
                    existing.Activate();
                    return existing;
                }
            }

            return AddWorksheet(workbook, null, null, null);
        }

        // Category URLs are supplied by the caller, not constructed here.
        // A missing URL never implies the document is missing from RA.
        public static Excel.Worksheet AddWorksheet(
            Excel.Workbook workbook,
            IReadOnlyDictionary<string, string> categoryUrls,
            int? fiscalYear,
            DateTime? auditEnd)
        {
            if (workbook == null) throw new ArgumentNullException(nameof(workbook));
            foreach (Excel.Worksheet existing in workbook.Worksheets)
                if (string.Equals(existing.Name, WorksheetName, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("A Dokumenty RA worksheet already exists.");

            var templates = RoboticAuditTemplateCatalog.Load();
            foreach (var template in templates)
                if (!StepNames.ContainsKey(template.Step))
                    throw new InvalidOperationException("Unknown RA workflow step: " + template.Step);

            Excel.Worksheet sheet;
            using (new ExcelApplicationStateScope(workbook.Application))
            {
                sheet = (Excel.Worksheet)workbook.Worksheets.Add(
                    After: workbook.Worksheets[workbook.Worksheets.Count]);
                sheet.Name = WorksheetName;

                ((Excel.Range)sheet.Cells[2, 1]).Value2 = "Dokumenty Robotic Audit";
                ((Excel.Range)sheet.Cells[2, 1]).Font.Bold = true;
                ((Excel.Range)sheet.Cells[2, 1]).Font.Size = 16;
                ((Excel.Range)sheet.Cells[3, 2]).Value2 = categoryUrls == null
                    ? "Náhľad katalógu – odkazy na dokumenty zatiaľ nie sú dostupné."
                    : "Odkazy poskytuje Robotic Audit; chýbajúci odkaz neznamená chýbajúci dokument.";
                ((Excel.Range)sheet.Cells[4, 1]).Value2 = "ID";
                ((Excel.Range)sheet.Cells[4, 2]).Value2 = "Dokument";
                ((Excel.Range)sheet.Range["A4:B4"]).Font.Bold = true;
                ((Excel.Range)sheet.Columns[1]).ColumnWidth = 12;
                ((Excel.Range)sheet.Columns[2]).ColumnWidth = 100;
                string step = null;
                int row = 5;
                int indent = 0;
                foreach (var template in templates)
                {
                    if (template.Step != step)
                    {
                        step = template.Step;
                        indent = 0;
                        Excel.Range section = (Excel.Range)sheet.Cells[row++, 2];
                        section.Value2 = "Krok " + step + " – " + StepNames[step];
                        section.Font.Bold = true;
                        section.Font.Size = 12;
                    }

                    if (!template.IsDocument && template.HeadingLevel < 0)
                        continue;

                    Excel.Range idCell = (Excel.Range)sheet.Cells[row, 1];
                    Excel.Range nameCell = (Excel.Range)sheet.Cells[row, 2];
                    idCell.NumberFormat = "@";
                    idCell.Value2 = template.TemplateId;
                    nameCell.NumberFormat = "@";
                    string caption = template.GetDisplayName(fiscalYear, auditEnd);
                    nameCell.Value2 = caption;
                    if (template.HeadingLevel >= 0)
                    {
                        indent = template.HeadingLevel + 1;
                        nameCell.IndentLevel = template.HeadingLevel;
                        nameCell.Font.Bold = true;
                    }
                    else
                    {
                        nameCell.IndentLevel = indent;
                        string url;
                        Uri uri;
                        if (categoryUrls != null && categoryUrls.TryGetValue(template.TemplateId, out url) &&
                            Uri.TryCreate(url, UriKind.Absolute, out uri) && uri.Scheme == Uri.UriSchemeHttps)
                        {
                            sheet.Hyperlinks.Add(nameCell, url, Type.Missing, "Otvoriť v Robotic Audit", caption);
                        }
                    }
                    row++;
                }

                Excel.Range names = sheet.Range[sheet.Cells[3, 2], sheet.Cells[row - 1, 2]];
                names.WrapText = true;
                names.EntireRow.AutoFit();
            }

            AuditNavigationWorksheet.AddReturnLinks(workbook);
            AuditNavigationWorksheet.Refresh(workbook);
            sheet.Activate();
            return sheet;
        }
    }
}
