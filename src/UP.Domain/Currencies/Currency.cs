using UP.Domain.Ordering;

namespace UP.Domain.Currencies;

public sealed class Currency : ISortable
{
    private const int AmountDecimals = 2;

    public Guid Id { get; set; }

    public int SortOrder { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Symbol { get; set; } = string.Empty;

    public bool IsBase { get; set; }

    public decimal Rate { get; set; } = 1m;

    public DateTimeOffset CreatedAt { get; set; }

    public decimal FromBase(decimal baseAmount) =>
        Math.Round(baseAmount * Rate, AmountDecimals, MidpointRounding.AwayFromZero);
}
