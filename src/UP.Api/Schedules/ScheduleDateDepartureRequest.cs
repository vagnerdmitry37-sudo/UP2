namespace UP.Api.Schedules;

public sealed record ScheduleDateDepartureRequest(DateOnly Date, TimeOnly? DepartureTime);
