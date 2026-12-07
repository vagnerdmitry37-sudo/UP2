namespace UP.Domain.MvpSchedules;

public sealed class MvpScheduleOverride
{
    public DateOnly From { get; set; }

    public DateOnly To { get; set; }

    public List<TimeOnly> DepartureTimes { get; set; } = [];
}
