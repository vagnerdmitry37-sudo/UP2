namespace UP.Domain.Schedules;

public static class ScheduleDepartures
{
    public static IReadOnlyList<ScheduledDeparture> Between(Schedule schedule, DateOnly from, DateOnly to)
    {
        List<ScheduledDeparture> departures = [];
        for (DateOnly date = from; date <= to; date = date.AddDays(1))
        {
            departures.AddRange(DepartureTimesOn(schedule, date)
                .Order()
                .Select(time => new ScheduledDeparture(date, time)));
        }

        return departures;
    }

    private static IEnumerable<TimeOnly?> DepartureTimesOn(Schedule schedule, DateOnly date)
    {
        ScheduleOverride? dateOverride = schedule.Overrides
            .Find(scheduleOverride => scheduleOverride.From <= date && date <= scheduleOverride.To);
        if (dateOverride is not null)
        {
            return dateOverride.DepartureTimes.Select(time => (TimeOnly?)time);
        }

        if (date < schedule.ActiveFrom || date > schedule.ActiveTo)
        {
            return [];
        }

        return schedule.Availability switch
        {
            ScheduleAvailability.EveryDay when schedule.DailyDepartureTimes.Count == 0 => [null],
            ScheduleAvailability.EveryDay => schedule.DailyDepartureTimes.Select(time => (TimeOnly?)time),
            ScheduleAvailability.Weekdays => schedule.WeekdayDepartures
                .Where(departure => departure.Day == date.DayOfWeek)
                .Select(departure => departure.DepartureTime),
            _ => [],
        };
    }
}
