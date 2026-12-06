namespace UP.Domain.MvpSchedules;

public sealed class MvpScheduleDateDeparture
{
    public DateOnly Date { get; set; }

    public TimeOnly? DepartureTime { get; set; }
}
