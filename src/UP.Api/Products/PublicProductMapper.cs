using System.Globalization;

using UP.Api.Products.PlanSteps;
using UP.Application.Products;
using UP.Domain.Products;
using UP.Domain.Schedules;

namespace UP.Api.Products;

internal static class PublicProductMapper
{
    public static PublicProductResponse ToResponse(this PublishedProduct published)
    {
        int totalMinutes = published.PlanSteps.Sum(step => step.DurationMinutes ?? 0);
        bool hasDurations = totalMinutes > 0;

        return new PublicProductResponse(
            published.Details.ToResponse(),
            published.PlanSteps.ToResponses(),
            hasDurations ? DurationText.Format(totalMinutes) : null,
            hasDurations ? [.. published.Departures.Select(departure => ToResponse(departure, published.PlanSteps))] : []);
    }

    private static ProductDepartureResponse ToResponse(ProductDeparture departure, IReadOnlyList<PlanStep> planSteps) => new(
        FormatTime(departure.StartTime),
        departure.Days.Count > 0 ? FormatDays(departure.Days) : string.Join(", ", departure.Dates.Select(FormatDates)),
        StepTimes(departure.StartTime, planSteps));

    private static Dictionary<Guid, string> StepTimes(TimeOnly startTime, IReadOnlyList<PlanStep> planSteps)
    {
        Dictionary<Guid, string> stepTimes = [];
        TimeOnly stepStart = startTime;

        foreach (PlanStep step in planSteps)
        {
            if (step.DurationMinutes is > 0 and int durationMinutes)
            {
                TimeOnly stepEnd = stepStart.AddMinutes(durationMinutes);
                stepTimes[step.Id] = $"{FormatTime(stepStart)} – {FormatTime(stepEnd)}";
                stepStart = stepEnd;
            }
            else
            {
                stepTimes[step.Id] = FormatTime(stepStart);
            }
        }

        return stepTimes;
    }

    private static string FormatDays(IReadOnlyList<DayOfWeek> days)
    {
        if (days.Count == Enum.GetValues<DayOfWeek>().Length)
        {
            return "Every day";
        }

        return string.Join(", ", days.Select(CultureInfo.InvariantCulture.DateTimeFormat.GetAbbreviatedDayName));
    }

    private static string FormatDates(ScheduleOverride dates) => dates.From == dates.To
        ? FormatDate(dates.From)
        : $"{FormatDate(dates.From)} – {FormatDate(dates.To)}";

    private static string FormatDate(DateOnly date) => date.ToString("d MMM yyyy", CultureInfo.InvariantCulture);

    private static string FormatTime(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);
}
