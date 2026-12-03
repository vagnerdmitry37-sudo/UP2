using UP.Domain.Products;

namespace UP.Application.ProductPlanSteps;

public sealed record ProductPlanStepsPage(IReadOnlyList<ProductPlanStep> Items, int TotalRecords);
