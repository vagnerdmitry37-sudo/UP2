using Riok.Mapperly.Abstractions;

using UP.Api.Customers;
using UP.Api.OrderItems;
using UP.Application.Orders;
using UP.Domain.Orders;

namespace UP.Api.Orders;

[Mapper]
[UseStaticMapper(typeof(CustomerMapper))]
[UseStaticMapper(typeof(OrderItemMapper))]
internal static partial class OrderMapper
{
    [MapperIgnoreTarget(nameof(Order.Id))]
    [MapperIgnoreTarget(nameof(Order.Number))]
    [MapperIgnoreTarget(nameof(Order.Status))]
    [MapperIgnoreTarget(nameof(Order.Customer))]
    [MapperIgnoreTarget(nameof(Order.CreatedAt))]
    [MapperIgnoreTarget(nameof(Order.TotalPrice))]
    [MapperIgnoreTarget(nameof(Order.CurrencyCode))]
    [MapperIgnoreTarget(nameof(Order.SortOrder))]
    public static partial Order ToOrder(this CreateOrderRequest request);

    [MapperIgnoreTarget(nameof(Order.Number))]
    [MapperIgnoreTarget(nameof(Order.Status))]
    [MapperIgnoreTarget(nameof(Order.Customer))]
    [MapperIgnoreTarget(nameof(Order.CreatedAt))]
    [MapperIgnoreTarget(nameof(Order.TotalPrice))]
    [MapperIgnoreTarget(nameof(Order.CurrencyCode))]
    [MapperIgnoreTarget(nameof(Order.Items))]
    [MapperIgnoreTarget(nameof(Order.SortOrder))]
    public static partial Order ToOrder(this UpdateOrderRequest request);

    [MapperIgnoreSource(nameof(Order.CustomerId))]
    [MapProperty(nameof(Order.Items), nameof(OrderResponse.Items), Use = nameof(ToResponsesBySortOrder))]
    [MapperIgnoreSource(nameof(Order.SortOrder))]
    public static partial OrderResponse ToResponse(this Order order);

    public static partial IReadOnlyList<OrderResponse> ToResponses(this IReadOnlyList<Order> orders);

    public static partial OrdersPageResponse ToResponse(this OrdersPage page);

    private static IReadOnlyList<OrderItemResponse> ToResponsesBySortOrder(List<OrderItem> items) =>
        [.. items.OrderBy(item => item.SortOrder).ThenBy(item => item.Id).Select(item => item.ToResponse())];
}
