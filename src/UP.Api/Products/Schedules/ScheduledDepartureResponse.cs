namespace UP.Api.Products.Schedules;

public sealed record ScheduledDepartureResponse(DateOnly Date, TimeOnly? Time);
