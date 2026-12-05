namespace UP.Domain.MvpPlans;

public sealed class MvpPlanWeekdayDeparture
{
    public DayOfWeek Day { get; set; }

    public TimeOnly? StartTime { get; set; }
}
