using UP.Domain.Currencies;

namespace UP.Domain.Products;

public sealed class ProductPrice
{
    public Guid ProductId { get; set; }

    public Guid CurrencyId { get; set; }

    public Currency? Currency { get; set; }

    public decimal Amount { get; set; }

    public bool IsCalculated { get; set; }
}
