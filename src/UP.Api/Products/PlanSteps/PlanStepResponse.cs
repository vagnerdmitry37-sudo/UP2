namespace UP.Api.Products.PlanSteps;

public sealed record PlanStepResponse(
    Guid Id,
    int SortOrder,
    string Icon,
    int? DurationMinutes,
    string? Duration,
    Dictionary<string, string> Title,
    Dictionary<string, string> Description);
