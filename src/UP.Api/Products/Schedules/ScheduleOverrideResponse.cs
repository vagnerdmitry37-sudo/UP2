namespace UP.Api.Products.Schedules;

public sealed record ScheduleOverrideResponse(DateOnly From, DateOnly To, IReadOnlyList<TimeOnly> DepartureTimes);
