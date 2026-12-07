namespace UP.Domain.Schedules;

public sealed class Schedule
{
    public Guid Id { get; set; }

    public Guid ProductId { get; set; }

    public ScheduleAvailability Availability { get; set; }

    public DateOnly? ActiveFrom { get; set; }

    public DateOnly? ActiveTo { get; set; }

    public int? DurationMinutes { get; set; }

    public List<TimeOnly> DailyDepartureTimes { get; set; } = [];

    public List<ScheduleWeekdayDeparture> WeekdayDepartures { get; set; } = [];

    public List<ScheduleDateDeparture> DateDepartures { get; set; } = [];

    public List<ScheduleOverride> Overrides { get; set; } = [];
}
