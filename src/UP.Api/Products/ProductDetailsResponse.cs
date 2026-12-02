using UP.Api.Images;
using UP.Api.MeetingPoints;
using UP.Domain.Products;

namespace UP.Api.Products;

public sealed record ProductDetailsResponse(
    Guid Id,
    ProductType Type,
    ProductStatus Status,
    Dictionary<string, string> Name,
    Dictionary<string, string> SeoDescription,
    Dictionary<string, string> ShortDescription,
    Dictionary<string, string> Plan,
    IndividualTransferResponse? IndividualTransfer,
    IReadOnlyList<ProductPriceResponse> Prices,
    IReadOnlyList<ImageResponse> Images,
    IReadOnlyList<MeetingPointDetailsResponse> MeetingPoints);
