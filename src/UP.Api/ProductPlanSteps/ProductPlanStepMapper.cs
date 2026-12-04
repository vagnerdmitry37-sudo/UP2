using System.Globalization;

using Riok.Mapperly.Abstractions;

using UP.Application.ProductPlanSteps;
using UP.Domain.Products;

namespace UP.Api.ProductPlanSteps;

[Mapper]
internal static partial class ProductPlanStepMapper
{
    private const string TimeFormat = "HH:mm";

    [MapperIgnoreTarget(nameof(ProductPlanStep.Id))]
    [MapperIgnoreTarget(nameof(ProductPlanStep.ProductId))]
    [MapperIgnoreTarget(nameof(ProductPlanStep.SortOrder))]
    public static partial ProductPlanStep ToProductPlanStep(this CreateProductPlanStepRequest request);

    [MapperIgnoreTarget(nameof(ProductPlanStep.ProductId))]
    [MapperIgnoreTarget(nameof(ProductPlanStep.SortOrder))]
    public static partial ProductPlanStep ToProductPlanStep(this UpdateProductPlanStepRequest request);

    [MapperIgnoreSource(nameof(ProductPlanStep.ProductId))]
    [MapPropertyFromSource(nameof(ProductPlanStepResponse.Time), Use = nameof(FormatTime))]
    public static partial ProductPlanStepResponse ToResponse(this ProductPlanStep step);

    public static partial IReadOnlyList<ProductPlanStepResponse> ToResponses(this IReadOnlyList<ProductPlanStep> steps);

    public static partial ProductPlanStepsPageResponse ToResponse(this ProductPlanStepsPage page);

    private static string? FormatTime(ProductPlanStep step)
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
