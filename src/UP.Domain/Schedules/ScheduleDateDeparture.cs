namespace UP.Domain.Schedules;

public sealed class ScheduleDateDeparture
{
    public DateOnly Date { get; set; }

    public TimeOnly? DepartureTime { get; set; }
}
