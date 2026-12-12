using UP.Domain.Currencies;
using UP.Domain.Ordering;
using UP.Domain.Schedules;

namespace UP.Domain.Products;

public sealed class Product : ISortable
{
    public Guid Id { get; set; }

    public int SortOrder { get; set; }

    public ProductType Type { get; set; }

    public PricingType PricingType => ProductTypeRules.PricingType(Type);

    public PickupKind PickupKind => ProductTypeRules.Pickup(Type);

    public bool NeedsDropoff => ProductTypeRules.NeedsDropoff(Type);

    public ProductStatus Status { get; set; }

    public Dictionary<string, string> Name { get; set; } = [];

    public Dictionary<string, string> SeoDescription { get; set; } = [];

    public Dictionary<string, string> ShortDescription { get; set; } = [];

    public Dictionary<string, string> Description { get; set; } = [];

    public Dictionary<string, string> Included { get; set; } = [];

    public Dictionary<string, string> NotIncluded { get; set; } = [];

    public Dictionary<string, string> From { get; set; } = [];

    public Dictionary<string, string> To { get; set; } = [];

    public List<ProductPrice> Prices { get; set; } = [];

    public List<ProductMeetingPoint> MeetingPoints { get; set; } = [];

    public List<ProductVehicle> Vehicles { get; set; } = [];

    public List<PlanStep> PlanSteps { get; set; } = [];

    public Schedule? Schedule { get; set; }

    public IEnumerable<Dictionary<string, string>> RequiredTexts() => [Name, SeoDescription, From, To];

    public IEnumerable<Dictionary<string, string>> OptionalTexts() => [ShortDescription, Description, Included, NotIncluded];

    public IEnumerable<Dictionary<string, string>> Texts() => [.. RequiredTexts(), .. OptionalTexts()];

    public void AddCalculatedPrices(IReadOnlyList<Currency> currencies)
    {
        Currency? baseCurrency = currencies.FirstOrDefault(currency => currency.IsBase);
        ProductPrice? basePrice = Prices.Find(price => price.CurrencyId == baseCurrency?.Id);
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
