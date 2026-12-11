using System.ComponentModel.DataAnnotations;

namespace UP.Api.Products.Schedules;

public sealed record ScheduleWeekdayDepartureRequest(
    [EnumDataType(typeof(DayOfWeek))] DayOfWeek Day,
    TimeOnly? DepartureTime);
