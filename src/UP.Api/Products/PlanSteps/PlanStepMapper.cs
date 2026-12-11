using System.Globalization;

using Riok.Mapperly.Abstractions;

using UP.Application.Products.PlanSteps;
using UP.Domain.Products;

namespace UP.Api.Products.PlanSteps;

[Mapper]
internal static partial class PlanStepMapper
{
    private const string TimeFormat = "HH:mm";

    [MapperIgnoreTarget(nameof(PlanStep.Id))]
    [MapperIgnoreTarget(nameof(PlanStep.ProductId))]
    [MapperIgnoreTarget(nameof(PlanStep.SortOrder))]
    public static partial PlanStep ToPlanStep(this CreatePlanStepRequest request);

    [MapperIgnoreTarget(nameof(PlanStep.ProductId))]
    [MapperIgnoreTarget(nameof(PlanStep.SortOrder))]
    public static partial PlanStep ToPlanStep(this UpdatePlanStepRequest request);

    [MapperIgnoreSource(nameof(PlanStep.ProductId))]
    [MapPropertyFromSource(nameof(PlanStepResponse.Time), Use = nameof(FormatTime))]
    public static partial PlanStepResponse ToResponse(this PlanStep step);

    public static partial IReadOnlyList<PlanStepResponse> ToResponses(this IReadOnlyList<PlanStep> steps);

    public static partial PlanStepsPageResponse ToResponse(this PlanStepsPage page);

    private static string? FormatTime(PlanStep step)
    {
        if (step.StartTime is not TimeOnly startTime)
        {
            return null;
        }

        string start = startTime.ToString(TimeFormat, CultureInfo.InvariantCulture);
        if (step.EndTime is not TimeOnly endTime)
        {
            return start;
        }

        return $"{start} – {endTime.ToString(TimeFormat, CultureInfo.InvariantCulture)}";
    }
}
