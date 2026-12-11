using UP.Domain.Products;

namespace UP.Application.Products.PlanSteps;

public sealed record PlanStepsPage(IReadOnlyList<PlanStep> Items, int TotalRecords);
