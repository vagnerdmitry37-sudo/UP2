using UP.Domain.Orders;

namespace UP.Application.OrderItems;

public interface IOrderItemService
{
    Task<OrderItemsPage?> GetAllAsync(Guid orderId, int first, int rows, CancellationToken cancellationToken);

    Task<IReadOnlyList<OrderItem>?> GetByIdsAsync(
        Guid orderId,
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken);

    Task<OrderItemsResult> CreateAsync(
        Guid orderId,
        IReadOnlyList<OrderItem> items,
        CancellationToken cancellationToken);

    Task<OrderItemsResult> UpdateAsync(
        Guid orderId,
        IReadOnlyList<OrderItem> items,
        CancellationToken cancellationToken);

    Task<OrderItemsResult> DeleteAsync(Guid orderId, IReadOnlyList<Guid> ids, CancellationToken cancellationToken);

    Task<bool> MoveAsync(Guid orderId, Guid id, Guid targetId, CancellationToken cancellationToken);
}
