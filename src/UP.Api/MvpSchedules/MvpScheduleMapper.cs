using Riok.Mapperly.Abstractions;

using UP.Domain.MvpSchedules;

namespace UP.Api.MvpSchedules;

[Mapper]
internal static partial class MvpScheduleMapper
{
    [MapperIgnoreTarget(nameof(MvpSchedule.Id))]
    [MapperIgnoreTarget(nameof(MvpSchedule.ProductId))]
    public static partial MvpSchedule ToMvpSchedule(this UpdateMvpScheduleRequest request);

    [MapperIgnoreSource(nameof(MvpSchedule.Id))]
    [MapperIgnoreSource(nameof(MvpSchedule.ProductId))]
    public static partial MvpScheduleResponse ToResponse(this MvpSchedule schedule);
}
