using System.ComponentModel.DataAnnotations;

namespace UP.Api.Schedules;

public sealed record ScheduleWeekdayDepartureRequest(
    [EnumDataType(typeof(DayOfWeek))] DayOfWeek Day,
    TimeOnly? DepartureTime);
