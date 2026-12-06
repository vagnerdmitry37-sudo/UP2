namespace UP.Api.MvpSchedules;

public sealed record MvpScheduleExclusionRequest(DateOnly From, DateOnly To, TimeOnly? DepartureTime);
