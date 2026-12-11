namespace UP.Api.Products;

public sealed record ProductDepartureResponse(
    TimeOnly StartTime,
    IReadOnlyList<DayOfWeek> Days,
    IReadOnlyList<DepartureDatesResponse> Dates,
    Dictionary<Guid, StepTimeResponse> StepTimes);
