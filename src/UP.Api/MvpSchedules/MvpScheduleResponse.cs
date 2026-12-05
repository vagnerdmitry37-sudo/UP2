using UP.Domain.MvpSchedules;

namespace UP.Api.MvpSchedules;

public sealed record MvpScheduleResponse(
    MvpScheduleAvailability Availability,
    DateOnly? AvailableFrom,
    DateOnly? AvailableTo,
    int? DurationMinutes,
    IReadOnlyList<TimeOnly> DailyStartTimes,
    IReadOnlyList<MvpScheduleWeekdayDepartureResponse> WeekdayDepartures,
    IReadOnlyList<MvpScheduleDateDepartureResponse> DateDepartures,
    IReadOnlyList<MvpScheduleExclusionResponse> Exclusions);
