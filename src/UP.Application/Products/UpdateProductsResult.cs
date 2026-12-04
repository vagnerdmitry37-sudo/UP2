using UP.Domain.Products;

namespace UP.Application.Products;

public sealed record UpdateProductsResult(
    IReadOnlyList<Product> Updated,
    IReadOnlyList<Guid> MissingIds,
    IReadOnlyList<Guid> TypeChangedIds,
    ProductPricesError? PricesError,
    ProductTranslationsError? TranslationsError,
    IReadOnlyList<Guid> MissingMeetingPointIds,
    IReadOnlyList<Guid> MissingVehicleIds);
