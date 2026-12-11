using UP.Api.Products.PlanSteps;

namespace UP.Api.Products;

public sealed record PublicProductResponse(
    ProductDetailsResponse Product,
    IReadOnlyList<PlanStepResponse> PlanSteps,
    string? Duration,
    IReadOnlyList<ProductDepartureResponse> Departures);
