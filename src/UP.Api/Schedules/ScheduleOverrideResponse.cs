namespace UP.Api.Schedules;

public sealed record ScheduleOverrideResponse(DateOnly From, DateOnly To, IReadOnlyList<TimeOnly> DepartureTimes);
