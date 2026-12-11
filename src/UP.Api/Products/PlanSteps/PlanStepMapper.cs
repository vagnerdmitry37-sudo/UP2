using Riok.Mapperly.Abstractions;

using UP.Application.Products.PlanSteps;
using UP.Domain.Products;

namespace UP.Api.Products.PlanSteps;

[Mapper]
internal static partial class PlanStepMapper
{
    [MapperIgnoreTarget(nameof(PlanStep.Id))]
    [MapperIgnoreTarget(nameof(PlanStep.ProductId))]
    [MapperIgnoreTarget(nameof(PlanStep.SortOrder))]
    public static partial PlanStep ToPlanStep(this CreatePlanStepRequest request);

    [MapperIgnoreTarget(nameof(PlanStep.ProductId))]
    [MapperIgnoreTarget(nameof(PlanStep.SortOrder))]
    public static partial PlanStep ToPlanStep(this UpdatePlanStepRequest request);

    [MapperIgnoreSource(nameof(PlanStep.ProductId))]
    [MapPropertyFromSource(nameof(PlanStepResponse.Duration), Use = nameof(FormatDuration))]
    public static partial PlanStepResponse ToResponse(this PlanStep step);

    public static partial IReadOnlyList<PlanStepResponse> ToResponses(this IReadOnlyList<PlanStep> steps);

    public static partial PlanStepsPageResponse ToResponse(this PlanStepsPage page);

    private static string? FormatDuration(PlanStep step) =>
        step.DurationMinutes is > 0 and int durationMinutes ? DurationText.Format(durationMinutes) : null;
}
