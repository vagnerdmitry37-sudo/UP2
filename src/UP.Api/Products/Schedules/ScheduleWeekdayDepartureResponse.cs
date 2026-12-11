namespace UP.Api.Products.Schedules;

public sealed record ScheduleWeekdayDepartureResponse(DayOfWeek Day, TimeOnly? DepartureTime);
