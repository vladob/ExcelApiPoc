using ExcelApiPoc.Api.Data;
using Xunit;

namespace ExcelApiPoc.Api.Tests;

public sealed class CalculationPeriodTests
{
    [Fact]
    public void LegacyCallsRemainCalendarYear()
    {
        var p = CalculationPeriod.Resolve(2026, null, null);
        Assert.Equal("2026-01", p.FromMonth); Assert.Equal("2026-12", p.ToMonth);
    }
    [Fact]
    public void ExactNonCalendarPeriodIsPreserved()
    {
        var p = CalculationPeriod.Resolve(2026, new DateTime(2025,10,1), new DateTime(2026,9,30));
        Assert.Equal("2025-10", p.FromMonth); Assert.Equal("2026-09", p.ToMonth);
    }
    [Fact]
    public void IncompleteReversedAndPartialMonthPeriodsAreRejected()
    {
        Assert.Throws<ArgumentException>(() => CalculationPeriod.Resolve(2026,new DateTime(2025,10,1),null));
        Assert.Throws<ArgumentException>(() => CalculationPeriod.Resolve(2026,new DateTime(2025,10,2),new DateTime(2026,9,30)));
        Assert.Throws<ArgumentException>(() => CalculationPeriod.Resolve(2026,new DateTime(2025,10,1),new DateTime(2026,9,29)));
        Assert.Throws<ArgumentException>(() => CalculationPeriod.Resolve(2025,new DateTime(2025,10,1),new DateTime(2026,9,30)));
        Assert.Throws<ArgumentException>(() => CalculationPeriod.Resolve(2026,new DateTime(2026,10,1),new DateTime(2026,9,30)));
    }
}
