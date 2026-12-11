using UP.Domain.Products;

namespace UP.Application.Products.PlanSteps;

public sealed record PlanStepsResult(
    IReadOnlyList<PlanStep> Items,
    PlanStepError? Error = null,
    string ErrorDetail = "");
