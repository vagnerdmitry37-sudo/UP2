using UP.Api.Customers;
using UP.Api.OrderItems;
using UP.Domain.Orders;

namespace UP.Api.Orders;

public sealed record OrderResponse(
    Guid Id,
    string Number,
    OrderStatus Status,
    CustomerResponse? Customer,
    DateTimeOffset CreatedAt,
    decimal TotalPrice,
    string CurrencyCode,
    IReadOnlyList<OrderItemResponse> Items);
