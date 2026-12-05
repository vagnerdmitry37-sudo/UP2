using UP.Domain.Currencies;
using UP.Domain.MvpSchedules;
using UP.Domain.Ordering;

namespace UP.Domain.Products;

public abstract class Product(ProductType type) : ISortable
{
    public Guid Id { get; set; }

    public int SortOrder { get; set; }

    public ProductType Type { get; set; } = type;

    public ProductStatus Status { get; set; }

    public int? DurationMinutes { get; set; }

    public List<ProductDeparture> Departures { get; set; } = [];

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

    public List<ProductPlanStep> PlanSteps { get; set; } = [];

    public MvpSchedule? MvpSchedule { get; set; }

    public virtual IEnumerable<Dictionary<string, string>> RequiredTexts() => [Name, SeoDescription, From, To];

    public virtual IEnumerable<Dictionary<string, string>> OptionalTexts() => [ShortDescription, Description, Included, NotIncluded];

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
