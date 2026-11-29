using UP.Domain.Orders;

namespace UP.Application.OrderItems;

public sealed record OrderItemsPage(IReadOnlyList<OrderItem> Items, int TotalRecords);
