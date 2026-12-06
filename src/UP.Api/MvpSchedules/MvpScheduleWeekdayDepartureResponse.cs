namespace UP.Api.MvpSchedules;

public sealed record MvpScheduleWeekdayDepartureResponse(DayOfWeek Day, TimeOnly? DepartureTime);
