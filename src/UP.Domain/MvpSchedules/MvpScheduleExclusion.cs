namespace UP.Domain.MvpSchedules;

public sealed class MvpScheduleExclusion
{
    public DateOnly From { get; set; }

    public DateOnly To { get; set; }

    public TimeOnly? DepartureTime { get; set; }
}
