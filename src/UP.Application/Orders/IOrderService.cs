using UP.Domain.Orders;

namespace UP.Application.Orders;

public interface IOrderService
{
    Task<CreateOrdersResult> CreateAsync(IReadOnlyList<Order> orders, CancellationToken cancellationToken);

    Task<UpdateOrdersResult> UpdateAsync(IReadOnlyList<Order> orders, CancellationToken cancellationToken);

    Task<Order?> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Order>> GetByIdsAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken);

    Task<OrdersPage> GetAllAsync(int first, int rows, CancellationToken cancellationToken);

    Task<IReadOnlyList<Guid>> DeleteAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken);

    Task<bool> MoveAsync(Guid id, Guid targetId, CancellationToken cancellationToken);
}
