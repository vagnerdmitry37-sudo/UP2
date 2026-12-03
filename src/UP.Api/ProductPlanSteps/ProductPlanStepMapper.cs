using Riok.Mapperly.Abstractions;

using UP.Application.ProductPlanSteps;
using UP.Domain.Products;

namespace UP.Api.ProductPlanSteps;

[Mapper]
internal static partial class ProductPlanStepMapper
{
    [MapperIgnoreTarget(nameof(ProductPlanStep.Id))]
    [MapperIgnoreTarget(nameof(ProductPlanStep.ProductId))]
    [MapperIgnoreTarget(nameof(ProductPlanStep.SortOrder))]
    public static partial ProductPlanStep ToProductPlanStep(this CreateProductPlanStepRequest request);

    [MapperIgnoreTarget(nameof(ProductPlanStep.ProductId))]
    [MapperIgnoreTarget(nameof(ProductPlanStep.SortOrder))]
    public static partial ProductPlanStep ToProductPlanStep(this UpdateProductPlanStepRequest request);

    [MapperIgnoreSource(nameof(ProductPlanStep.ProductId))]
    public static partial ProductPlanStepResponse ToResponse(this ProductPlanStep step);

    public static partial IReadOnlyList<ProductPlanStepResponse> ToResponses(this IReadOnlyList<ProductPlanStep> steps);

    public static partial ProductPlanStepsPageResponse ToResponse(this ProductPlanStepsPage page);
}
