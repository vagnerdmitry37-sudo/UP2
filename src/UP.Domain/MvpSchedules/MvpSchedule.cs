namespace UP.Domain.MvpSchedules;

public sealed class MvpSchedule
{
    public Guid Id { get; set; }

    public Guid ProductId { get; set; }

    public MvpScheduleAvailability Availability { get; set; }

    public DateOnly? AvailableFrom { get; set; }

    public DateOnly? AvailableTo { get; set; }

    public int? DurationMinutes { get; set; }

    public List<TimeOnly> DailyStartTimes { get; set; } = [];

    public List<MvpScheduleWeekdayDeparture> WeekdayDepartures { get; set; } = [];

    public List<MvpScheduleDateDeparture> DateDepartures { get; set; } = [];

    public List<MvpScheduleExclusion> Exclusions { get; set; } = [];
}
