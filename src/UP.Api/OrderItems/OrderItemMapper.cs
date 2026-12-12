using Riok.Mapperly.Abstractions;

using UP.Application.OrderItems;
using UP.Domain.Orders;

namespace UP.Api.OrderItems;

[Mapper]
internal static partial class OrderItemMapper
{
    [MapperIgnoreTarget(nameof(OrderItem.Id))]
    [MapperIgnoreTarget(nameof(OrderItem.OrderId))]
    [MapperIgnoreTarget(nameof(OrderItem.ProductType))]
    [MapperIgnoreTarget(nameof(OrderItem.ProductName))]
    [MapperIgnoreTarget(nameof(OrderItem.UnitPrice))]
    [MapperIgnoreTarget(nameof(OrderItem.StartsAt))]
    [MapperIgnoreTarget(nameof(OrderItem.TotalPrice))]
    [MapperIgnoreTarget(nameof(OrderItem.SortOrder))]
    public static partial OrderItem ToOrderItem(this CreateOrderItemRequest request);

    [MapperIgnoreTarget(nameof(OrderItem.OrderId))]
    [MapperIgnoreTarget(nameof(OrderItem.ProductType))]
    [MapperIgnoreTarget(nameof(OrderItem.ProductName))]
    [MapperIgnoreTarget(nameof(OrderItem.UnitPrice))]
    [MapperIgnoreTarget(nameof(OrderItem.StartsAt))]
    [MapperIgnoreTarget(nameof(OrderItem.TotalPrice))]
    [MapperIgnoreTarget(nameof(OrderItem.SortOrder))]
    public static partial OrderItem ToOrderItem(this UpdateOrderItemRequest request);

    [MapperIgnoreSource(nameof(OrderItem.OrderId))]
    [MapperIgnoreSource(nameof(OrderItem.SortOrder))]
    public static partial OrderItemResponse ToResponse(this OrderItem item);

    public static partial IReadOnlyList<OrderItemResponse> ToResponses(this IReadOnlyList<OrderItem> items);

    public static partial OrderItemsPageResponse ToResponse(this OrderItemsPage page);
}
