using UP.Domain.Products;

namespace UP.Api.Products;

public sealed record ProductResponse(
    Guid Id,
    ProductType Type,
    string Name,
    string SeoDescription,
    string ShortDescription,
    TransferRouteResponse? Route,
    IReadOnlyList<ProductPriceResponse> Prices);
