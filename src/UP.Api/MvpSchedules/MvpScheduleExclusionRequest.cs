namespace UP.Api.MvpSchedules;

public sealed record MvpScheduleExclusionRequest(DateOnly Date, TimeOnly? DepartureTime);
