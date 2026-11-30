namespace UP.Application.Products;

public sealed record ProductPricesError(IReadOnlyList<Guid> MissingCurrencyIds, string? BaseCurrencyCode);
