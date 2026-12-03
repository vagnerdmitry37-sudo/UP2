using UP.Domain.Products;

namespace UP.Application.ProductPlanSteps;

public interface IProductPlanStepService
{
    Task<ProductPlanStepsPage?> GetAllAsync(Guid productId, int first, int rows, CancellationToken cancellationToken);

    Task<IReadOnlyList<ProductPlanStep>?> GetByIdsAsync(
        Guid productId,
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken);

    Task<ProductPlanStepsResult> CreateAsync(
        Guid productId,
        IReadOnlyList<ProductPlanStep> steps,
        CancellationToken cancellationToken);

    Task<ProductPlanStepsResult> UpdateAsync(
        Guid productId,
        IReadOnlyList<ProductPlanStep> steps,
        CancellationToken cancellationToken);

    Task<ProductPlanStepsResult> DeleteAsync(Guid productId, IReadOnlyList<Guid> ids, CancellationToken cancellationToken);

    Task<bool> MoveAsync(Guid productId, Guid id, Guid targetId, CancellationToken cancellationToken);
}
