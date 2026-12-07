namespace UP.Api.Schedules;

public sealed record ScheduleWeekdayDepartureResponse(DayOfWeek Day, TimeOnly? DepartureTime);
