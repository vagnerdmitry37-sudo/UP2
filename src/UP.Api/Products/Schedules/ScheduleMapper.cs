using Riok.Mapperly.Abstractions;

using UP.Domain.Schedules;

namespace UP.Api.Products.Schedules;

[Mapper]
internal static partial class ScheduleMapper
{
    [MapperIgnoreTarget(nameof(Schedule.Id))]
    [MapperIgnoreTarget(nameof(Schedule.ProductId))]
    public static partial Schedule ToSchedule(this UpdateScheduleRequest request);

    [MapperIgnoreSource(nameof(Schedule.Id))]
    [MapperIgnoreSource(nameof(Schedule.ProductId))]
    public static partial ScheduleResponse ToResponse(this Schedule schedule);

    public static partial IReadOnlyList<ScheduledDepartureResponse> ToResponses(this IReadOnlyList<ScheduledDeparture> departures);
}
