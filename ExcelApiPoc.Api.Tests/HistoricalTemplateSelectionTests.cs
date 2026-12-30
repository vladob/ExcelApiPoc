using ExcelApiPoc.Api.Data;
using ExcelApiPoc.Api.Models;
using Xunit;

namespace ExcelApiPoc.Api.Tests;

public sealed class HistoricalTemplateSelectionTests
{
    private static CalculationReportCandidate Evidence(long id = 100) => new() {
        Ico = "12345678", FinancialReportId = id, FinancialStatementId = 50,
        RegisterUzTemplateId = 699, AccountFrameworkId = 2, FrameworkCode = "BUSINESS",
        PeriodFrom = "2024-10", PeriodTo = "2025-09", CalculationImplemented = true
    };

    [Fact]
    public void SameTemplateCanBeIdentifiedDespiteDifferentFiledAmounts()
    {
        var older = Evidence();
        var newer = Evidence(101) with { SubmissionDate = new DateTime(2026, 1, 1) };
        Assert.Same(newer, CalculationReportCandidateSelection.SelectPriorTemplate(new[] { older, newer }, "12345678", 2026));
        Assert.Throws<CalculationPackageSelectionException>(() =>
            CalculationReportCandidateSelection.SelectExactlyOne(new[] { older, newer }, "12345678", 2026));
    }

    [Theory]
    [InlineData("template")]
    [InlineData("framework")]
    [InlineData("period")]
    public void ConflictingHistoricalEvidenceIsNotGuessed(string conflict)
    {
        var first = Evidence();
        var second = conflict switch {
            "template" => Evidence(101) with { RegisterUzTemplateId = 690 },
            "framework" => Evidence(101) with { AccountFrameworkId = 3 },
            _ => Evidence(101) with { PeriodFrom = "2025-01" }
        };
        var ex = Assert.Throws<CalculationPackageSelectionException>(() =>
            CalculationReportCandidateSelection.SelectPriorTemplate(new[] { first, second }, "12345678", 2026));
        Assert.Equal(CalculationPackageSelectionFailure.MultipleCalculationReports, ex.Failure);
    }

    [Fact]
    public void UnimplementedHistoricalTemplateDoesNotBecomeCalculable()
    {
        var ex = Assert.Throws<CalculationPackageSelectionException>(() =>
            CalculationReportCandidateSelection.SelectPriorTemplate(new[] { Evidence() with { CalculationImplemented = false } }, "12345678", 2026));
        Assert.Equal(CalculationPackageSelectionFailure.CalculationNotImplemented, ex.Failure);
    }

    [Fact]
    public void HistoricalResponseKeepsEvidenceSeparateFromOfficialReportIdentity()
    {
        var period = CalculationPeriod.Resolve(2026, new DateTime(2025,10,1), new DateTime(2026,9,30));
        var package = new AuditTemplatePackageV2 { ApplicableDate = new DateOnly(2026,12,31) };
        var fallback = AuditCalculationPackageService.CreateSelection(Evidence(), period, 2026, package, true);
        Assert.Equal(2, fallback.ContractVersion);
        Assert.Null(fallback.FinancialReportId);
        Assert.Null(fallback.FinancialStatementId);
        Assert.Equal(100L, fallback.TemplateEvidenceReportId);
        Assert.Equal("2024-10", fallback.TemplateEvidencePeriodFrom);
        Assert.Equal(period.Start, fallback.PeriodStart);
        Assert.Equal(2026, fallback.FiscalYear);
        Assert.Contains("not substituted", fallback.SelectionNotice);
        Assert.Same(package, fallback.CalculationPackage);
        var exact = AuditCalculationPackageService.CreateSelection(Evidence(), period, 2026, package, false);
        Assert.Equal(1, exact.ContractVersion);
        Assert.Equal(100L, exact.FinancialReportId);
        Assert.Equal("2025-10", exact.TemplateEvidencePeriodFrom);
        Assert.Null(exact.SelectionNotice);
    }
}
