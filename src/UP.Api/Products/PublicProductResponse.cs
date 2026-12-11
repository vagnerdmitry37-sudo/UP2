using UP.Api.Products.PlanSteps;

namespace UP.Api.Products;

public sealed record PublicProductResponse(
    ProductDetailsResponse Product,
    IReadOnlyList<PlanStepResponse> PlanSteps,
    int? DurationMinutes,
    IReadOnlyList<ProductDepartureResponse> Departures);
