namespace UP.Domain.Schedules;

public sealed class ScheduleOverride
{
    public DateOnly From { get; set; }

    public DateOnly To { get; set; }

    public List<TimeOnly> DepartureTimes { get; set; } = [];
}
