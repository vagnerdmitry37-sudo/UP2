using UP.Domain.MvpSchedules;

namespace UP.Api.MvpSchedules;

public sealed record MvpScheduleResponse(
    MvpScheduleAvailability Availability,
    DateOnly? ActiveFrom,
    DateOnly? ActiveTo,
    int? DurationMinutes,
    IReadOnlyList<TimeOnly> DailyDepartureTimes,
    IReadOnlyList<MvpScheduleWeekdayDepartureResponse> WeekdayDepartures,
    IReadOnlyList<MvpScheduleDateDepartureResponse> DateDepartures,
    IReadOnlyList<MvpScheduleExclusionResponse> Exclusions);
