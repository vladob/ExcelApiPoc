using ExcelApiPoc.AddIn.Services;

namespace ExcelApiPoc.AccountingImport.Tests;

public class AccountConclusionTransferTests
{
    [Fact]
    public void DestinationBlankRowsDoNotShiftAccountMappings()
    {
        var values = (object[,])Array.CreateInstance(typeof(object), new[] { 5, 3 }, new[] { 1, 1 });
        values[2, 1] = "012";
        values[4, 1] = "019";
        values[4, 2] = "Keep this conclusion";
        var rows = AccountConclusionTransfer.DestinationRows(values, values, 5, 3, 1);
        Assert.Equal(2, rows.Count);
        Assert.Equal(2, rows["012"]);
        Assert.Equal(4, rows["019"]);
        var runs = AccountConclusionTransfer.Runs(rows.Values);
        Assert.Equal(2, runs.Count); // The blank intervening row is never overwritten.
        Assert.Equal("Keep this conclusion", values[4, 2]);
    }

    [Theory]
    [InlineData("Orphan conclusion")]
    [InlineData("=\"\"")]
    public void DestinationMissingCodeWithContentOrFormulaIsNotSilentlySkipped(string content)
    {
        var values = new object[,] { { "", "" } };
        var formulas = new object[,] { { "", content } };
        var error = Assert.Throws<InvalidOperationException>(() =>
            AccountConclusionTransfer.DestinationRows(values, formulas, 1, 2, 1));
        Assert.Contains("table row 1", error.Message);
        Assert.Contains("no AccountCode", error.Message);
    }

    [Fact]
    public void DestinationDuplicateCodesAcrossBlankRowsStillFail()
    {
        var data = new object[,] { { "019", "" }, { "", "" }, { 19d, "" } };
        Assert.Throws<InvalidOperationException>(() => AccountConclusionTransfer.DestinationRows(data, data, 3, 2, 1));
    }

    [Fact]
    public void DestinationEmptyTableAndSingleBlankRowAreValid()
    {
        Assert.Empty(AccountConclusionTransfer.DestinationRows(null!, null!, 0, 7, 1));
        Assert.Empty(AccountConclusionTransfer.DestinationRows(null!, null!, 1, 1, 1));
        var data = new object[,] { { "", "013" } };
        Assert.Equal(1, AccountConclusionTransfer.DestinationRows(data, data, 1, 2, 2)["013"]);
    }

    [Fact]
    public void LegacyLookupUsesTheSelectedAccountAndNormalizesBothSides()
    {
        Assert.Equal("=IF(A65=\"\",\"\",XLOOKUP(RIGHT(\"000\"&A65,3),RIGHT(\"000\"&AuditAccountConclusions[AccountCode],3),AuditAccountConclusions[Conclusion]&\"\",\"\",0))",
            AccountConclusionTransfer.ConclusionFormula(65));
    }

    [Fact]
    public void LegacyLinkEscapesSheetNamesAndRequiresAllLinkComponents()
    {
        string formula = AccountConclusionTransfer.LinkFormula(45);
        Assert.StartsWith("=IF(OR(A45=\"\",", formula);
        Assert.Contains("[SourceWorkbook]", formula);
        Assert.Contains("[SourceWorksheet]", formula);
        Assert.Contains("[SourceCell]", formula);
        Assert.Contains(",\"'\",\"''\")", formula);
        Assert.EndsWith(",\"↗\"))", formula);
        Assert.DoesNotContain("A65", formula);
    }

    [Fact]
    public void DetectsOldRepeatedAccountFormulasAndPartialCorruption()
    {
        var data = (object[,])Array.CreateInstance(typeof(object), new[] { 2, 4 }, new[] { 1, 1 });
        data[1, 1] = "013";
        data[2, 1] = "019";
        for (int row = 1; row <= 2; row++)
            for (int col = 2; col <= 4; col++)
                data[row, col] = AccountConclusionTransfer.IndexFormulas[col - 2];
        Assert.True(AccountConclusionTransfer.IndexFormulasMatch(data, 2));
        data[2, 2] = "=IF(_AuditConclusion_013=\"\",\"\",_AuditConclusion_013)";
        Assert.False(AccountConclusionTransfer.IndexFormulasMatch(data, 2));
        data[2, 2] = AccountConclusionTransfer.IndexFormulas[0];
        data[2, 3] = null!;
        Assert.False(AccountConclusionTransfer.IndexFormulasMatch(data, 2));
        Assert.Contains("[@AccountCode]", AccountConclusionTransfer.IndexFormulas[0]);
        Assert.Contains("[@AccountCode]", AccountConclusionTransfer.IndexFormulas[1]);
    }

    [Theory]
    [InlineData("013", "013")]
    [InlineData("13", "013")]
    [InlineData(" 355 ", "355")]
    public void NormalizesSyntheticAccounts(string value, string expected)
        => Assert.Equal(expected, AccountConclusionTransfer.Normalize(value!));

    [Fact]
    public void AcceptsExcelNumericAccount()
        => Assert.Equal("013", AccountConclusionTransfer.Normalize(13d));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("13.5")]
    [InlineData("0131")]
    [InlineData("#REF!")]
    public void RejectsInvalidAccounts(string? value)
        => Assert.Throws<InvalidOperationException>(() => AccountConclusionTransfer.Normalize(value!));

    [Fact]
    public void BatchesOnlyAdjacentMatchedRows()
    {
        var runs = AccountConclusionTransfer.Runs(new[] { 8, 2, 1, 5, 5, 9 });
        Assert.Equal(3, runs.Count);
        Assert.Equal(new[] { 1, 2 }, runs[0]);
        Assert.Equal(new[] { 5, 5 }, runs[1]);
        Assert.Equal(new[] { 8, 9 }, runs[2]);
        Assert.Empty(AccountConclusionTransfer.Runs(Array.Empty<int>()));
    }

    [Fact]
    public void ReadsScalarAndOneBasedExcelArrays()
    {
        Assert.Null(AccountConclusionTransfer.ValueAt(null!, 1, 1));
        Assert.Equal("013", AccountConclusionTransfer.ValueAt("013", 1, 1));
        var data = (object[,])Array.CreateInstance(typeof(object), new[] { 2, 2 }, new[] { 1, 1 });
        data[1, 1] = "013";
        data[2, 2] = "Conclusion";
        Assert.Equal("013", AccountConclusionTransfer.ValueAt(data, 1, 1));
        Assert.Equal("Conclusion", AccountConclusionTransfer.ValueAt(data, 2, 2));
        Assert.Equal("x", AccountConclusionTransfer.ValueAt(new object[,] { { "x" } }, 1, 1));
    }
}
