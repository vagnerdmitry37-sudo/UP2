using UP.Api.Images;
using UP.Api.MeetingPoints;
using UP.Api.ProductPlanSteps;
using UP.Api.Vehicles;
using UP.Domain.Products;

namespace UP.Api.Products;

public sealed record ProductDetailsResponse(
    Guid Id,
    ProductType Type,
    ProductStatus Status,
    int? DurationMinutes,
    IReadOnlyList<ProductDepartureResponse> Departures,
    Dictionary<string, string> Name,
    Dictionary<string, string> SeoDescription,
    Dictionary<string, string> ShortDescription,
    Dictionary<string, string> Description,
    Dictionary<string, string> Included,
    Dictionary<string, string> NotIncluded,
    Dictionary<string, string> From,
    Dictionary<string, string> To,
    IReadOnlyList<ProductPriceResponse> Prices,
    IReadOnlyList<ImageResponse> Images,
    IReadOnlyList<MeetingPointDetailsResponse> MeetingPoints,
    IReadOnlyList<VehicleDetailsResponse> Vehicles,
    IReadOnlyList<ProductPlanStepResponse> PlanSteps);
