using System.ComponentModel.DataAnnotations;

namespace UP.Api.MvpSchedules;

public sealed record MvpScheduleWeekdayDepartureRequest(
    [EnumDataType(typeof(DayOfWeek))] DayOfWeek Day,
    TimeOnly? DepartureTime);
