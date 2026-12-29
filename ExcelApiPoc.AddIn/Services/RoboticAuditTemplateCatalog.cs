using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace ExcelApiPoc.AddIn.Services
{
    internal sealed class RoboticAuditTemplate
    {
        public int IdTemplate { get; set; }
        public string TemplateId { get; set; }
        public string AuditPosition { get; set; }
        public string Step { get; set; }
        public int DisplayOrder { get; set; }
        public string TemplateName { get; set; }
        public string[] DocAuditFirm { get; set; }
        public string[] DocUser { get; set; }
        public string Note { get; set; }

        public bool HasFlag(string flag)
        {
            return (DocAuditFirm ?? new string[0]).Contains(flag, StringComparer.Ordinal) ||
                (DocUser ?? new string[0]).Contains(flag, StringComparer.Ordinal);
        }

        public int HeadingLevel => HasFlag("HDR0") ? 0 : HasFlag("HDR1") ? 1 :
            HasFlag("HDR2") ? 2 : -1;
        public bool IsDocument => HeadingLevel < 0 && !HasFlag("NUMBER");

        public string GetDisplayName(int? fiscalYear, DateTime? auditEnd)
        {
            string name = fiscalYear.HasValue ? TemplateName : TemplateName.Replace("za rok {YEAR}", "za auditované obdobie");
            return name
                .Replace("{YEAR}", fiscalYear.HasValue
                    ? fiscalYear.Value.ToString(CultureInfo.InvariantCulture) : "auditované obdobie")
                .Replace("{AUDIT_END}", auditEnd.HasValue
                    ? auditEnd.Value.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) : "koncu auditovaného obdobia");
        }
    }

    internal static class RoboticAuditTemplateCatalog
    {
        private const string ResourceName = "ExcelApiPoc.AddIn.Templates.RoboticAuditTemplates.json";

        public static IReadOnlyList<RoboticAuditTemplate> Load()
        {
            using (Stream stream = typeof(RoboticAuditTemplateCatalog).Assembly.GetManifestResourceStream(ResourceName))
            {
                if (stream == null)
                    throw new InvalidOperationException("Robotic Audit template catalogue is missing.");
                using (var reader = new StreamReader(stream))
                {
                    var items = JsonConvert.DeserializeObject<List<RoboticAuditTemplate>>(reader.ReadToEnd());
                    if (items == null || items.Count == 0 ||
                        items.Any(x => x == null || string.IsNullOrWhiteSpace(x.TemplateId) ||
                            string.IsNullOrWhiteSpace(x.TemplateName) || string.IsNullOrWhiteSpace(x.Step)) ||
                        items.Select(x => x.TemplateId).Distinct(StringComparer.Ordinal).Count() != items.Count ||
                        items.Select(x => x.DisplayOrder).Distinct().Count() != items.Count)
                        throw new InvalidDataException("Robotic Audit template catalogue is invalid.");
                    return items.OrderBy(x => x.DisplayOrder).ToList().AsReadOnly();
                }
            }
        }
    }
}
