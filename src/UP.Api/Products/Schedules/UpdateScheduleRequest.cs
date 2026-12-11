using System.ComponentModel.DataAnnotations;
using System.Globalization;

using UP.Domain.Schedules;

namespace UP.Api.Products.Schedules;

public sealed record UpdateScheduleRequest(
    [EnumDataType(typeof(ScheduleAvailability))] ScheduleAvailability Availability,
    DateOnly? ActiveFrom,
    DateOnly? ActiveTo,
    [Range(1, 10080)] int? DurationMinutes,
    [Required, MaxLength(UpdateScheduleRequest.MaxItems)] IReadOnlyList<TimeOnly> DailyDepartureTimes,
    [Required, MaxLength(UpdateScheduleRequest.MaxItems)] IReadOnlyList<ScheduleWeekdayDepartureRequest> WeekdayDepartures,
    [Required, MaxLength(UpdateScheduleRequest.MaxItems)] IReadOnlyList<ScheduleOverrideRequest> Overrides)
    : IValidatableObject
{
    public const int MaxItems = 500;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ActiveFrom > ActiveTo)
        {
            yield return new ValidationResult("The active period must end on or after its start.", [nameof(ActiveTo)]);
        }

        if (Availability != ScheduleAvailability.EveryDay && DailyDepartureTimes.Count > 0)
        {
            yield return new ValidationResult(
                "Daily departure times are used only when the product runs every day.",
                [nameof(DailyDepartureTimes)]);
        }

        if (Availability != ScheduleAvailability.Weekdays && WeekdayDepartures.Count > 0)
        {
            yield return new ValidationResult(
                "Weekday departures are used only when the product runs on selected weekdays.",
                [nameof(WeekdayDepartures)]);
        }

        if (Availability == ScheduleAvailability.Dates && (ActiveFrom is not null || ActiveTo is not null))
        {
            yield return new ValidationResult(
                "An active period is not used when the product runs on specific dates.",
                [nameof(ActiveFrom), nameof(ActiveTo)]);
        }

        if (Availability == ScheduleAvailability.Weekdays && WeekdayDepartures.Count == 0)
        {
            yield return new ValidationResult("Add at least one weekday departure.", [nameof(WeekdayDepartures)]);
        }

        if (Availability == ScheduleAvailability.Dates
            && !Overrides.Any(scheduleOverride => scheduleOverride.DepartureTimes.Count > 0))
        {
            yield return new ValidationResult("Add at least one departure date with departure times.", [nameof(Overrides)]);
        }

        if (DailyDepartureTimes.Distinct().Count() != DailyDepartureTimes.Count)
        {
            yield return new ValidationResult("Each daily departure time can appear only once.", [nameof(DailyDepartureTimes)]);
        }

        if (WeekdayDepartures.Distinct().Count() != WeekdayDepartures.Count)
        {
            yield return new ValidationResult("Each weekday departure can appear only once.", [nameof(WeekdayDepartures)]);
        }

        if (Overrides.Any(scheduleOverride => scheduleOverride.From > scheduleOverride.To))
        {
            yield return new ValidationResult("Each override must end on or after its start.", [nameof(Overrides)]);
        }

        if (Overrides.Any(scheduleOverride => scheduleOverride.DepartureTimes.Distinct().Count() != scheduleOverride.DepartureTimes.Count))
        {
            yield return new ValidationResult("Each departure time can appear only once in an override.", [nameof(Overrides)]);
        }

        if (FirstOverlappingOverrides() is var (first, second))
        {
            yield return new ValidationResult(
                $"Overrides {FormatRange(first)} and {FormatRange(second)} cover the same date.",
                [nameof(Overrides)]);
        }
    }

    private (ScheduleOverrideRequest First, ScheduleOverrideRequest Second)? FirstOverlappingOverrides()
    {
        List<ScheduleOverrideRequest> byStart = [.. Overrides.OrderBy(scheduleOverride => scheduleOverride.From)];
        return byStart.Zip(byStart.Skip(1))
            .Where(pair => pair.Second.From <= pair.First.To)
            .Select(pair => ((ScheduleOverrideRequest First, ScheduleOverrideRequest Second)?)pair)
            .FirstOrDefault();
    }

    private static string FormatRange(ScheduleOverrideRequest scheduleOverride) =>
        $"{scheduleOverride.From.ToString("d MMM", CultureInfo.InvariantCulture)} – "
        + scheduleOverride.To.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
}
