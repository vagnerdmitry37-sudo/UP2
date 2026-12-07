using System.ComponentModel.DataAnnotations;

namespace UP.Api.MvpSchedules;

public sealed record MvpScheduleOverrideRequest(
    DateOnly From,
    DateOnly To,
    [Required, MaxLength(MvpScheduleOverrideRequest.MaxDepartureTimes)] IReadOnlyList<TimeOnly> DepartureTimes)
{
    public const int MaxDepartureTimes = 288;
}
