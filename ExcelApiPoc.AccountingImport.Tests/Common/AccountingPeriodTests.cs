using ExcelApiPoc.AccountingImport.Models;
using ExcelApiPoc.AccountingImport.Services;
using ExcelApiPoc.AccountingImport.Services.Common;
using ExcelApiPoc.AccountingImport.Services.Layouts;

namespace ExcelApiPoc.AccountingImport.Tests.Common;

public sealed class AccountingPeriodTests
{
    [Fact]
    public void CalendarDefaultAndExplicitBoundariesAreInclusive()
    {
        var calendar = AccountingPeriod.Resolve(2026);
        Assert.False(calendar.Contains(new DateTime(2025, 12, 31)));
        Assert.True(calendar.Contains(new DateTime(2026, 12, 31, 23, 59, 59)));
        var custom = AccountingPeriod.Resolve(2026, new DateTime(2025, 10, 1), new DateTime(2026, 9, 30));
        Assert.True(custom.Contains(new DateTime(2025, 10, 1)));
        Assert.True(custom.Contains(new DateTime(2026, 9, 30, 23, 59, 59)));
        Assert.False(custom.Contains(new DateTime(2025, 9, 30)));
        Assert.False(custom.Contains(new DateTime(2026, 10, 1)));
        Assert.False(custom.Contains(DateTime.MinValue));
    }

    [Fact]
    public void InvalidOrIncompletePeriodIsNotSilentlyDefaulted()
    {
        Assert.Throws<ArgumentException>(() => AccountingPeriod.Resolve(2026, new DateTime(2025, 10, 1)));
        Assert.Throws<ArgumentException>(() => AccountingPeriod.Resolve(2025, new DateTime(2025, 10, 1), new DateTime(2026, 9, 30)));
        Assert.Throws<ArgumentException>(() => AccountingPeriod.Resolve(2026, new DateTime(2026, 10, 1), new DateTime(2026, 9, 30)));
    }

    [Fact]
    public void ExplicitPeriodRevisitsParserExclusionsButPreservesAuditorExclusions()
    {
        var journal = new JournalImport { FiscalYear = 2026 };
        foreach (var date in new[] { new DateTime(2025,10,1), new DateTime(2026,9,30), new DateTime(2025,9,30), new DateTime(2026,10,1) })
        {
            var row = new JournalRow { PostingDate = date, DebitAccount = "521100", DebitAmount = 10m, CreditAccount = "331100", CreditAmount = 10m };
            JournalDateReview.Apply(row, 2026, true);
            journal.Rows.Add(row);
        }
        journal.Rows.Add(new JournalRow { PostingDate = new DateTime(2025,12,1), DateExceptionResolution = JournalDateExceptionResolution.Excluded });
        Assert.Equal(2, JournalDateExceptionService.Apply(journal, 2026, new DateTime(2025,10,1), new DateTime(2026,9,30)));
        Assert.True(journal.Rows[0].UsedForReportCalculation);
        Assert.True(journal.Rows[1].UsedForReportCalculation);
        Assert.False(journal.Rows[2].UsedForReportCalculation);
        Assert.False(journal.Rows[3].UsedForReportCalculation);
        Assert.False(journal.Rows[4].UsedForReportCalculation);
        Assert.Equal(20m, CalculatedGeneralLedgerBuilder.Build(journal).Rows.Single(r => r.AccountCode == "521100").DebitTurnover);
    }

    [Fact]
    public void StagedCsvCoordinatorIncludesPreviousCalendarYearWithinExplicitPeriod()
    {
        string dir = Path.Combine(Path.GetTempPath(), "FiscalPeriod-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string path = Path.Combine(dir, "U_DENNIK_12345678_2026.CSV");
            File.WriteAllText(path, "\"12345678 Example\"\n\"Uctovny dennik\"\n" +
                "DD;CisloD;Datum;Popis operacie;Ucet_MD;Pol_MD;Zdr_MD;Str_MD;Zak_MD;Suma_MD;Ucet_D;Odd_D;Pol_D;Zdr_D;Str_D;Zak_D;Suma_D\n" +
                "ID;1;01.10.2025;Opening month;521100;;;;;10,00;331100;;;;;;10,00\n" +
                "ID;2;30.09.2026;Closing month;521100;;;;;20,00;331100;;;;;;20,00\n");
            var request = new AccountingImportRequest { AccountingFormat="IfoSoft", JournalFilePath=path,
                ExpectedIco="12345678", ExpectedFiscalYear=2026, PeriodStart=new DateTime(2025,10,1), PeriodEnd=new DateTime(2026,9,30) };
            var journal = AccountingImportCoordinator.CreateDefault().Import(request).Journal;
            Assert.Equal(2, journal.Rows.Count);
            Assert.All(journal.Rows, row => Assert.True(row.UsedForReportCalculation));
            Assert.DoesNotContain(journal.ImportReport.Diagnostics, d => d.Code == "dateReviewRequired");
            Assert.Equal(30m, CalculatedGeneralLedgerBuilder.Build(journal).Rows.Single(r => r.AccountCode=="521100").DebitTurnover);
            request.PeriodStart=null;request.PeriodEnd=null;
            var legacy = AccountingImportCoordinator.CreateDefault().Import(request).Journal;
            Assert.False(legacy.Rows[0].UsedForReportCalculation);
            Assert.True(legacy.Rows[1].UsedForReportCalculation);
        }
        finally { Directory.Delete(dir,true); }
    }
}
