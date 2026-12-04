namespace UP.Api.ProductPlanSteps;

public sealed record ProductPlanStepResponse(
    Guid Id,
    int SortOrder,
    string Icon,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    string? Time,
    Dictionary<string, string> Title,
    Dictionary<string, string> Description);
