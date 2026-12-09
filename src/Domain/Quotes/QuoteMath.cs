namespace StsServiceDesk.Domain.Quotes;

/// <summary>
/// Money math for a quote. Decimal, not double: 0.1 + 0.2 is exact in decimal and not in binary floating point.
/// Rounding is half away from zero to two places, which is the rule a parts counter expects.
/// </summary>
public static class QuoteMath
{
    public static decimal LineTotal(decimal quantity, decimal unitPrice)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");
        }

        if (unitPrice < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(unitPrice), "Unit price cannot be negative.");
        }

        return decimal.Round(quantity * unitPrice, 2, MidpointRounding.AwayFromZero);
    }

    public static decimal Sum(IEnumerable<decimal> lineTotals)
    {
        ArgumentNullException.ThrowIfNull(lineTotals);
        return lineTotals.Sum();
    }
}
