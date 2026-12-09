using StsServiceDesk.Domain.Quotes;

namespace StsServiceDesk.Api.UnitTests;

public sealed class QuoteMathTests
{
    [Fact]
    public void Line_total_multiplies_and_rounds_half_away_from_zero()
    {
        Assert.Equal(20.00m, QuoteMath.LineTotal(2, 10.00m));
        Assert.Equal(142.50m, QuoteMath.LineTotal(1.5m, 95.00m));
        Assert.Equal(10.01m, QuoteMath.LineTotal(1, 10.005m));
    }

    [Fact]
    public void Sum_adds_persisted_line_totals()
    {
        Assert.Equal(162.50m, QuoteMath.Sum([20.00m, 142.50m]));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Quantity_must_be_positive(decimal quantity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => QuoteMath.LineTotal(quantity, 10m));
    }

    [Fact]
    public void Unit_price_cannot_be_negative()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => QuoteMath.LineTotal(1, -0.01m));
    }
}
