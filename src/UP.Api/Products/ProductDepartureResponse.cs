namespace UP.Api.Products;

public sealed record ProductDepartureResponse(
    string StartTime,
    string Days,
    Dictionary<Guid, string> StepTimes);
