using UP.Domain.Currencies;
using UP.Domain.Products;

namespace UP.UnitTests.Products;

public sealed class ProductCalculatedPricesTests
{
    private static readonly Currency Euro = new() { Id = Guid.CreateVersion7(), Code = "EUR", IsBase = true };
    private static readonly Currency Koruna = new() { Id = Guid.CreateVersion7(), Code = "CZK", Rate = 25.123m };

    [Fact]
    public void Missing_currency_price_is_calculated_from_base_price_and_rounded_to_cents()
    {
        var product = new GroupExcursion { Prices = [new() { CurrencyId = Euro.Id, Amount = 10.05m }] };

        product.AddCalculatedPrices([Euro, Koruna]);

        ProductPrice korunaPrice = product.Prices.Single(price => price.CurrencyId == Koruna.Id);
        korunaPrice.Amount.ShouldBe(252.49m);
        korunaPrice.IsCalculated.ShouldBeTrue();
    }

    [Fact]
    public void Entered_price_is_kept_instead_of_calculated()
    {
        var product = new GroupExcursion
        {
            Prices =
            [
                new() { CurrencyId = Euro.Id, Amount = 10m },
                new() { CurrencyId = Koruna.Id, Amount = 300m },
            ],
        };

        product.AddCalculatedPrices([Euro, Koruna]);

        product.Prices.Single(price => price.CurrencyId == Koruna.Id).Amount.ShouldBe(300m);
    }
}
