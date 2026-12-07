using UP.Domain.Schedules;

namespace UP.Api.Schedules;

public sealed record ScheduleResponse(
    ScheduleAvailability Availability,
    DateOnly? ActiveFrom,
    DateOnly? ActiveTo,
    int? DurationMinutes,
    IReadOnlyList<TimeOnly> DailyDepartureTimes,
    IReadOnlyList<ScheduleWeekdayDepartureResponse> WeekdayDepartures,
    IReadOnlyList<ScheduleDateDepartureResponse> DateDepartures,
    IReadOnlyList<ScheduleOverrideResponse> Overrides);
