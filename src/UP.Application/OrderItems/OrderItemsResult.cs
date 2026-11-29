using UP.Application.Orders;
using UP.Domain.Orders;

namespace UP.Application.OrderItems;

public sealed record OrderItemsResult(
    IReadOnlyList<OrderItem> Items,
    OrderError? Error = null,
    string ErrorDetail = "");
