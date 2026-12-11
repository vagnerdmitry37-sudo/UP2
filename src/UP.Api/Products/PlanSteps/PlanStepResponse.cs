namespace UP.Api.Products.PlanSteps;

public sealed record PlanStepResponse(
    Guid Id,
    int SortOrder,
    string Icon,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    string? Time,
    Dictionary<string, string> Title,
    Dictionary<string, string> Description);
