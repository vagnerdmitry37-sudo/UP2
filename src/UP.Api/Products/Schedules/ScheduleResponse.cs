using UP.Domain.Schedules;

namespace UP.Api.Products.Schedules;

public sealed record ScheduleResponse(
    ScheduleAvailability Availability,
    DateOnly? ActiveFrom,
    DateOnly? ActiveTo,
    int? DurationMinutes,
    IReadOnlyList<TimeOnly> DailyDepartureTimes,
    IReadOnlyList<ScheduleWeekdayDepartureResponse> WeekdayDepartures,
    IReadOnlyList<ScheduleOverrideResponse> Overrides);
