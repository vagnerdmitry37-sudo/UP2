namespace UP.Api.ProductPlanSteps;

public sealed record ProductPlanStepsPageResponse(IReadOnlyList<ProductPlanStepResponse> Items, int TotalRecords);
