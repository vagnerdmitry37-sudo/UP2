using System.ComponentModel.DataAnnotations;

namespace UP.Api.Products.Schedules;

public sealed record ScheduleOverrideRequest(
    DateOnly From,
    DateOnly To,
    [Required, MaxLength(ScheduleOverrideRequest.MaxDepartureTimes)] IReadOnlyList<TimeOnly> DepartureTimes)
{
    public const int MaxDepartureTimes = 288;
}
