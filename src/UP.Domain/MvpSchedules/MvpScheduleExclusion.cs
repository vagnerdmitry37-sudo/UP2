namespace UP.Domain.MvpSchedules;

public sealed class MvpScheduleExclusion
{
    public DateOnly Date { get; set; }

    public TimeOnly? DepartureTime { get; set; }
}
