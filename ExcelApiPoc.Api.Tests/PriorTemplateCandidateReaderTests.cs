using System.Data;
using ExcelApiPoc.Api.Data;
using Xunit;

namespace ExcelApiPoc.Api.Tests;

public sealed class PriorTemplateCandidateReaderTests
{
    [Fact]
    public void ReadsRegistryBigintTemplateAlongsideLocalIntIdentifiers()
    {
        using var table = CreateRow(699L);
        using var reader = table.CreateDataReader();
        Assert.True(reader.Read());
        var candidate = CalculationReportCandidateRepository.ReadPriorTemplateCandidate(reader);
        Assert.Equal(699, candidate.RegisterUzTemplateId);
        Assert.Equal(112, candidate.TemplateId);
        Assert.Equal(2, candidate.AccountFrameworkId);
        Assert.Equal(9861081L, candidate.FinancialReportId);
        Assert.Null(candidate.ApprovalDate);
        Assert.Equal("2024-10", candidate.PeriodFrom);
        Assert.Equal("2025-09", candidate.PeriodTo);
    }

    [Fact]
    public void OutOfRangeRegistryTemplateIsNotTruncated()
    {
        using var table = CreateRow((long)int.MaxValue + 1);
        using var reader = table.CreateDataReader();
        Assert.True(reader.Read());
        Assert.Throws<OverflowException>(() => CalculationReportCandidateRepository.ReadPriorTemplateCandidate(reader));
    }

    private static DataTable CreateRow(long templateId)
    {
        var table = new DataTable();
        Type[] types = { typeof(long), typeof(string), typeof(string), typeof(string),
            typeof(long), typeof(DateTime), typeof(long), typeof(long), typeof(int), typeof(int),
            typeof(string), typeof(bool), typeof(DateTime), typeof(string), typeof(string) };
        for (int i = 0; i < types.Length; i++) table.Columns.Add("Column" + i, types[i]);
        table.Rows.Add(617146L, "35924586", "Example", DBNull.Value, 6609289L, DBNull.Value,
            9861081L, templateId, 112, 2, "BUSINESS", true, DBNull.Value, "2024-10", "2025-09");
        return table;
    }
}
