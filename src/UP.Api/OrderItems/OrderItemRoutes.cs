namespace UP.Api.OrderItems;

internal static class OrderItemRoutes
{
    public const string Base = "api/orders/{orderId:guid}/items";

    public const string ByIds = "by-ids";

    public const string Order = "order";
}
