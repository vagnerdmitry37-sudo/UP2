using UP.Domain.Products;

namespace UP.Application.Products;

public sealed record CreateProductsResult(
    IReadOnlyList<Product> Created,
    ProductPricesError? PricesError,
    ProductTranslationsError? TranslationsError,
    IReadOnlyList<Guid> MissingMeetingPointIds,
    IReadOnlyList<Guid> MissingVehicleIds);
