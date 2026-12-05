namespace UP.Domain.MvpPlans;

public sealed class MvpPlanExclusion
{
    public DateOnly Date { get; set; }

    public TimeOnly? StartTime { get; set; }
}
