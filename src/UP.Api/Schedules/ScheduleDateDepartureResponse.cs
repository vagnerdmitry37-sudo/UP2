namespace UP.Api.Schedules;

public sealed record ScheduleDateDepartureResponse(DateOnly Date, TimeOnly? DepartureTime);
