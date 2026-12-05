using System.ComponentModel.DataAnnotations;

using UP.Domain.MvpSchedules;

namespace UP.Api.MvpSchedules;

public sealed record UpdateMvpScheduleRequest(
    [EnumDataType(typeof(MvpScheduleAvailability))] MvpScheduleAvailability Availability,
    DateOnly? AvailableFrom,
    DateOnly? AvailableTo,
    [Range(1, 10080)] int? DurationMinutes,
    [Required, MaxLength(UpdateMvpScheduleRequest.MaxItems)] IReadOnlyList<TimeOnly> DailyStartTimes,
    [Required, MaxLength(UpdateMvpScheduleRequest.MaxItems)] IReadOnlyList<MvpScheduleWeekdayDepartureRequest> WeekdayDepartures,
    [Required, MaxLength(UpdateMvpScheduleRequest.MaxItems)] IReadOnlyList<MvpScheduleDateDepartureRequest> DateDepartures,
    [Required, MaxLength(UpdateMvpScheduleRequest.MaxItems)] IReadOnlyList<MvpScheduleExclusionRequest> Exclusions)
    : IValidatableObject
{
    public const int MaxItems = 500;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AvailableFrom > AvailableTo)
        {
            yield return new ValidationResult("The season must end on or after its start.", [nameof(AvailableTo)]);
        }

        if (Availability != MvpScheduleAvailability.EveryDay && DailyStartTimes.Count > 0)
        {
            yield return new ValidationResult(
                "Daily start times are used only when the product runs every day.",
                [nameof(DailyStartTimes)]);
        }

        if (Availability != MvpScheduleAvailability.Weekdays && WeekdayDepartures.Count > 0)
        {
            yield return new ValidationResult(
                "Weekday departures are used only when the product runs on selected weekdays.",
                [nameof(WeekdayDepartures)]);
        }

        if (Availability != MvpScheduleAvailability.Dates && DateDepartures.Count > 0)
        {
            yield return new ValidationResult(
                "Date departures are used only when the product runs on specific dates.",
                [nameof(DateDepartures)]);
        }

        if (Availability == MvpScheduleAvailability.Dates && (AvailableFrom is not null || AvailableTo is not null))
        {
            yield return new ValidationResult(
                "A season is not used when the product runs on specific dates.",
                [nameof(AvailableFrom), nameof(AvailableTo)]);
        }

        if (Availability == MvpScheduleAvailability.Weekdays && WeekdayDepartures.Count == 0)
        {
            yield return new ValidationResult("Add at least one weekday departure.", [nameof(WeekdayDepartures)]);
        }

        if (Availability == MvpScheduleAvailability.Dates && DateDepartures.Count == 0)
        {
            yield return new ValidationResult("Add at least one date departure.", [nameof(DateDepartures)]);
        }

        if (DailyStartTimes.Distinct().Count() != DailyStartTimes.Count)
        {
            yield return new ValidationResult("Each daily start time can appear only once.", [nameof(DailyStartTimes)]);
        }

        if (WeekdayDepartures.Distinct().Count() != WeekdayDepartures.Count)
        {
            yield return new ValidationResult("Each weekday departure can appear only once.", [nameof(WeekdayDepartures)]);
        }

        if (DateDepartures.Distinct().Count() != DateDepartures.Count)
        {
            yield return new ValidationResult("Each date departure can appear only once.", [nameof(DateDepartures)]);
        }

        if (Exclusions.Distinct().Count() != Exclusions.Count)
        {
            yield return new ValidationResult("Each exclusion can appear only once.", [nameof(Exclusions)]);
        }
    }
}
