namespace UP.Api.ProductPlanSteps;

public sealed record ProductPlanStepResponse(
    Guid Id,
    int SortOrder,
    string Icon,
    Dictionary<string, string> Title,
    Dictionary<string, string> Description);
