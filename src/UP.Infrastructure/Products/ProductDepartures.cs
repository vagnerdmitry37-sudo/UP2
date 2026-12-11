using UP.Application.Products;
using UP.Domain.Schedules;

namespace UP.Infrastructure.Products;

internal static class ProductDepartures
{
    public static IReadOnlyList<ProductDeparture> Upcoming(Schedule schedule, DateOnly today)
    {
        bool hasEnded = schedule.ActiveTo < today;
        List<TimeOnly> dailyTimes = hasEnded ? [] : schedule.DailyDepartureTimes;
        List<ScheduleWeekdayDeparture> weekdayDepartures = hasEnded ? [] : schedule.WeekdayDepartures;
        List<ScheduleOverride> overrides = [.. schedule.Overrides
            .Where(scheduleOverride => scheduleOverride.To >= today)
            .OrderBy(scheduleOverride => scheduleOverride.From)];

        IEnumerable<TimeOnly> startTimes = dailyTimes
            .Concat(weekdayDepartures.Select(departure => departure.DepartureTime).OfType<TimeOnly>())
            .Concat(overrides.SelectMany(scheduleOverride => scheduleOverride.DepartureTimes))
            .Distinct();

        IEnumerable<ProductDeparture> departures = startTimes.Select(startTime => new ProductDeparture(
            startTime,
            dailyTimes.Contains(startTime)
                ? Enum.GetValues<DayOfWeek>()
                : [.. weekdayDepartures.Where(departure => departure.DepartureTime == startTime).Select(departure => departure.Day).OrderBy(MondayFirst)],
            [.. overrides.Where(scheduleOverride => scheduleOverride.DepartureTimes.Contains(startTime))]));

        return [.. departures
            .OrderBy(departure => departure.Days.Count == 0)
            .ThenBy(departure => departure.Days.Select(MondayFirst).DefaultIfEmpty().Min())
            .ThenBy(departure => departure.Days.Count == 0 ? departure.Dates[0].From : DateOnly.MinValue)
            .ThenBy(departure => departure.StartTime)];
    }

    private static int MondayFirst(DayOfWeek day) => ((int)day + 6) % 7;
}
