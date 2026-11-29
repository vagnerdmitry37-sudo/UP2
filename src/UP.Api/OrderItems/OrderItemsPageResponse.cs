namespace UP.Api.OrderItems;

public sealed record OrderItemsPageResponse(IReadOnlyList<OrderItemResponse> Items, int TotalRecords);
