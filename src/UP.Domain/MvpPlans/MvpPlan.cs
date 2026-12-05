namespace UP.Domain.MvpPlans;

public sealed class MvpPlan
{
    public Guid Id { get; set; }

    public Guid ProductId { get; set; }

    public MvpPlanAvailability Availability { get; set; }

    public DateOnly? AvailableFrom { get; set; }

    public DateOnly? AvailableTo { get; set; }

    public int? DurationMinutes { get; set; }

    public List<TimeOnly> DailyStartTimes { get; set; } = [];

    public List<MvpPlanWeekdayDeparture> WeekdayDepartures { get; set; } = [];

    public List<MvpPlanDateDeparture> DateDepartures { get; set; } = [];

    public List<MvpPlanExclusion> Exclusions { get; set; } = [];
}
