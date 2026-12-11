using System.Globalization;

using UP.Api.Products.PlanSteps;
using UP.Api.ReferenceData;
using UP.Application.Products;
using UP.Domain.Products;
using UP.Domain.Schedules;
using UP.Domain.Settings;

namespace UP.Api.Products;

internal static class PublicProductMapper
{
    public static PublicProductResponse ToResponse(this PublishedProduct published, string? languageCode)
    {
        InterfaceLanguage language = LanguageOf(languageCode);
        int totalMinutes = published.PlanSteps.Sum(step => step.DurationMinutes ?? 0);
        bool hasDurations = totalMinutes > 0;

        return new PublicProductResponse(
            published.Details.ToResponse(),
            published.PlanSteps.ToResponses(),
            hasDurations ? DurationText.Format(totalMinutes) : null,
            hasDurations ? [.. published.Departures.Select(departure => ToResponse(departure, published.PlanSteps, language))] : []);
    }

    private static InterfaceLanguage LanguageOf(string? languageCode) => languageCode switch
    {
        "ru" => InterfaceLanguage.Russian,
        "cs" => InterfaceLanguage.Czech,
        _ => InterfaceLanguage.English,
    };

    private static ProductDepartureResponse ToResponse(
        ProductDeparture departure,
        IReadOnlyList<PlanStep> planSteps,
        InterfaceLanguage language) => new(
        FormatTime(departure.StartTime),
        departure.Days.Count > 0
            ? FormatDays(departure.Days, language)
            : string.Join(", ", departure.Dates.Select(dates => FormatDates(dates, language.Culture()))),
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

    private static string FormatDays(IReadOnlyList<DayOfWeek> days, InterfaceLanguage language)
    {
        if (days.Count == Enum.GetValues<DayOfWeek>().Length)
        {
            return ScheduleAvailability.EveryDay.Label(language);
        }

        CultureInfo culture = language.Culture();
        return string.Join(", ", days.Select(day => Capitalized(culture.DateTimeFormat.GetAbbreviatedDayName(day), culture)));
    }

    private static string Capitalized(string text, CultureInfo culture) =>
        text.Length == 0 ? text : char.ToUpper(text[0], culture) + text[1..];

    private static string FormatDates(ScheduleOverride dates, CultureInfo culture) => dates.From == dates.To
        ? FormatDate(dates.From, culture)
        : $"{FormatDate(dates.From, culture)} – {FormatDate(dates.To, culture)}";

    private static string FormatDate(DateOnly date, CultureInfo culture) => date.ToString("d MMM yyyy", culture);

    private static string FormatTime(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);
}
