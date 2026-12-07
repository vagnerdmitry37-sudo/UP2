namespace UP.Api.MvpSchedules;

public sealed record MvpScheduleOverrideResponse(DateOnly From, DateOnly To, IReadOnlyList<TimeOnly> DepartureTimes);
