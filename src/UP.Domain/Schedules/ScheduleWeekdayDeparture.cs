namespace UP.Domain.Schedules;

public sealed class ScheduleWeekdayDeparture
{
    public DayOfWeek Day { get; set; }

    public TimeOnly? DepartureTime { get; set; }
}
