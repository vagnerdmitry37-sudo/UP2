using UP.Domain.Products;

namespace UP.Application.ProductPlanSteps;

public sealed record ProductPlanStepsResult(
    IReadOnlyList<ProductPlanStep> Items,
    ProductPlanStepError? Error = null,
    string ErrorDetail = "");
