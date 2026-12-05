namespace UP.Domain.MvpPlans;

public sealed class MvpPlanDateDeparture
{
    public DateOnly Date { get; set; }

    public TimeOnly? StartTime { get; set; }
}
