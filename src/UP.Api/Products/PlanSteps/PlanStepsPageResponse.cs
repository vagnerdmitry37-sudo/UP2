namespace UP.Api.Products.PlanSteps;

public sealed record PlanStepsPageResponse(IReadOnlyList<PlanStepResponse> Items, int TotalRecords);
