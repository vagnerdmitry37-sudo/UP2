using UP.Domain.Orders;

namespace UP.Application.Orders;

public sealed record CreateOrdersResult(
    IReadOnlyList<Order> Created,
    OrderError? Error = null,
    string ErrorDetail = "");
