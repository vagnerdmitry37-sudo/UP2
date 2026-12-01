using UP.Api.Images;
using UP.Domain.Products;

namespace UP.Api.Products;

public sealed record ProductDetailsResponse(
    Guid Id,
    ProductType Type,
    string Name,
    string SeoDescription,
    string ShortDescription,
    TransferRouteResponse? Route,
    IReadOnlyList<ProductPriceResponse> Prices,
    IReadOnlyList<ProductTranslationResponse> Translations,
    IReadOnlyList<ImageResponse> Images);
