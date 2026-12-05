namespace UP.Domain.MvpSchedules;

public sealed class MvpScheduleWeekdayDeparture
{
    public DayOfWeek Day { get; set; }

    public TimeOnly? StartTime { get; set; }
}
