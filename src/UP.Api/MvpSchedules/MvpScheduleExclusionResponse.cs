namespace UP.Api.MvpSchedules;

public sealed record MvpScheduleExclusionResponse(DateOnly From, DateOnly To, TimeOnly? DepartureTime);
