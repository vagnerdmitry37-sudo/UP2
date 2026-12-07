using System.ComponentModel.DataAnnotations;

using UP.Domain.Schedules;

namespace UP.Api.Schedules;

public sealed record UpdateScheduleRequest(
    [EnumDataType(typeof(ScheduleAvailability))] ScheduleAvailability Availability,
    DateOnly? ActiveFrom,
    DateOnly? ActiveTo,
    [Range(1, 10080)] int? DurationMinutes,
    [Required, MaxLength(UpdateScheduleRequest.MaxItems)] IReadOnlyList<TimeOnly> DailyDepartureTimes,
    [Required, MaxLength(UpdateScheduleRequest.MaxItems)] IReadOnlyList<ScheduleWeekdayDepartureRequest> WeekdayDepartures,
    [Required, MaxLength(UpdateScheduleRequest.MaxItems)] IReadOnlyList<ScheduleDateDepartureRequest> DateDepartures,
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

        if (Availability != ScheduleAvailability.Dates && DateDepartures.Count > 0)
        {
            yield return new ValidationResult(
                "Date departures are used only when the product runs on specific dates.",
                [nameof(DateDepartures)]);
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

        if (Availability == ScheduleAvailability.Dates && DateDepartures.Count == 0)
        {
            yield return new ValidationResult("Add at least one date departure.", [nameof(DateDepartures)]);
        }

        if (DailyDepartureTimes.Distinct().Count() != DailyDepartureTimes.Count)
        {
            yield return new ValidationResult("Each daily departure time can appear only once.", [nameof(DailyDepartureTimes)]);
        }

        if (WeekdayDepartures.Distinct().Count() != WeekdayDepartures.Count)
        {
            yield return new ValidationResult("Each weekday departure can appear only once.", [nameof(WeekdayDepartures)]);
        }

        if (DateDepartures.Distinct().Count() != DateDepartures.Count)
        {
            yield return new ValidationResult("Each date departure can appear only once.", [nameof(DateDepartures)]);
        }

        if (Overrides.Any(scheduleOverride => scheduleOverride.From > scheduleOverride.To))
        {
            yield return new ValidationResult("Each override must end on or after its start.", [nameof(Overrides)]);
        }

        if (Overrides.Any(scheduleOverride => scheduleOverride.DepartureTimes.Distinct().Count() != scheduleOverride.DepartureTimes.Count))
        {
            yield return new ValidationResult("Each departure time can appear only once in an override.", [nameof(Overrides)]);
        }

        if (HaveOverlappingOverrides())
        {
            yield return new ValidationResult("Overrides must not cover the same date.", [nameof(Overrides)]);
        }
    }

    private bool HaveOverlappingOverrides()
    {
        List<ScheduleOverrideRequest> byStart = [.. Overrides.OrderBy(scheduleOverride => scheduleOverride.From)];
        return byStart.Zip(byStart.Skip(1)).Any(pair => pair.Second.From <= pair.First.To);
    }
}
