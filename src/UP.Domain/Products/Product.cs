using UP.Domain.Currencies;

namespace UP.Domain.Products;

public sealed class Product
{
    public Guid Id { get; set; }

    public ProductType Type { get; set; }

    public string Name { get; set; } = string.Empty;

    public string SeoDescription { get; set; } = string.Empty;

    public string ShortDescription { get; set; } = string.Empty;

    public TransferRoute? Route { get; set; }

    public List<ProductPrice> Prices { get; set; } = [];

    public List<ProductTranslation> Translations { get; set; } = [];

    public void AddCalculatedPrices(IReadOnlyList<Currency> currencies)
    {
        ProductPrice? basePrice = Prices.Find(price => price.Currency?.IsBase == true);
        if (basePrice is null)
        {
            return;
        }

        foreach (Currency currency in currencies)
        {
            if (Prices.Exists(price => price.CurrencyId == currency.Id))
            {
                continue;
            }

            Prices.Add(new ProductPrice
            {
                ProductId = Id,
                CurrencyId = currency.Id,
                Currency = currency,
                Amount = currency.FromBase(basePrice.Amount),
                IsCalculated = true,
            });
        }
    }
}
