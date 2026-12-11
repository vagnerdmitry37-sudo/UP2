using UP.Domain.Products;

namespace UP.Application.Products;

public sealed record PublishedProduct(
    ProductDetails Details,
    IReadOnlyList<PlanStep> PlanSteps,
    IReadOnlyList<ProductDeparture> Departures);
