using UP.Domain.Products;

namespace UP.Application.Products.PlanSteps;

public interface IPlanStepService
{
    Task<PlanStepsPage?> GetAllAsync(Guid productId, int first, int rows, CancellationToken cancellationToken);

    Task<IReadOnlyList<PlanStep>?> GetByIdsAsync(
        Guid productId,
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken);

    Task<PlanStepsResult> CreateAsync(
        Guid productId,
        IReadOnlyList<PlanStep> steps,
        CancellationToken cancellationToken);

    Task<PlanStepsResult> UpdateAsync(
        Guid productId,
        IReadOnlyList<PlanStep> steps,
        CancellationToken cancellationToken);

    Task<PlanStepsResult> DeleteAsync(Guid productId, IReadOnlyList<Guid> ids, CancellationToken cancellationToken);

    Task<bool> MoveAsync(Guid productId, Guid id, Guid targetId, CancellationToken cancellationToken);
}
