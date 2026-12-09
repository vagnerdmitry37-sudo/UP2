using UP.Domain.Products;

namespace UP.Application.PlanSteps;

public sealed record PlanStepsPage(IReadOnlyList<PlanStep> Items, int TotalRecords);
