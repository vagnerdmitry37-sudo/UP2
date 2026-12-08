using UP.Domain.Products;

namespace UP.Api.Products;

public sealed record ProductResponse(
    Guid Id,
    ProductType Type,
    PricingType PricingType,
    ProductStatus Status,
    string Name,
    string SeoDescription,
    string ShortDescription,
    IReadOnlyList<ProductPriceResponse> Prices,
    string? ThumbnailUrl);
