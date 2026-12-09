namespace UP.Api.PlanSteps;

public sealed record PlanStepsPageResponse(IReadOnlyList<PlanStepResponse> Items, int TotalRecords);
