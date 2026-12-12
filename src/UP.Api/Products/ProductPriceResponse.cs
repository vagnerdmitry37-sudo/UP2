namespace UP.Api.Products;

public sealed record ProductPriceResponse(
    Guid CurrencyId,
    string CurrencyCode,
    string CurrencySymbol,
    decimal Amount,
    bool IsCalculated,
    bool IsBase);
