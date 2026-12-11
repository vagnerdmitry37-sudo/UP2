using UP.Api.Products.PlanSteps;
using UP.Application.Products;
using UP.Domain.Products;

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
            hasDurations ? totalMinutes : null,
            hasDurations ? [.. published.Departures.Select(departure => ToResponse(departure, published.PlanSteps))] : []);
    }

    private static ProductDepartureResponse ToResponse(ProductDeparture departure, IReadOnlyList<PlanStep> planSteps) => new(
        departure.StartTime,
        departure.Days,
        [.. departure.Dates.Select(dates => new DepartureDatesResponse(dates.From, dates.To))],
        StepTimes(departure.StartTime, planSteps));

    private static Dictionary<Guid, StepTimeResponse> StepTimes(TimeOnly startTime, IReadOnlyList<PlanStep> planSteps)
    {
        Dictionary<Guid, StepTimeResponse> stepTimes = [];
        TimeOnly stepStart = startTime;

        foreach (PlanStep step in planSteps)
        {
            if (step.DurationMinutes is > 0 and int durationMinutes)
            {
                TimeOnly stepEnd = stepStart.AddMinutes(durationMinutes);
                stepTimes[step.Id] = new StepTimeResponse(stepStart, stepEnd);
                stepStart = stepEnd;
            }
            else
            {
                stepTimes[step.Id] = new StepTimeResponse(stepStart, null);
            }
        }

        return stepTimes;
    }
}
