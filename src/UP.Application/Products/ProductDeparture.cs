using UP.Domain.Schedules;

namespace UP.Application.Products;

public sealed record ProductDeparture(
    TimeOnly StartTime,
    IReadOnlyList<DayOfWeek> Days,
    IReadOnlyList<ScheduleOverride> Dates);
