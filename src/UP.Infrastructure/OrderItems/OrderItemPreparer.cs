using Microsoft.EntityFrameworkCore;

using UP.Application.OrderItems;
using UP.Application.Orders;
using UP.Domain.Orders;
using UP.Domain.Products;
using UP.Infrastructure.Persistence;

namespace UP.Infrastructure.OrderItems;

internal static class OrderItemPreparer
{
    public static async Task<OrderItemsResult?> PrepareAsync(
        AppDbContext dbContext,
        IReadOnlyList<OrderItem> items,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        OrderItem? pastItem = items.FirstOrDefault(item => item.StartsAt <= now);
        if (pastItem is not null)
        {
            return new OrderItemsResult(
                [],
                OrderError.StartsInPast,
                $"Start time {pastItem.StartsAt:O} is in the past.");
        }

        List<Guid> productIds = [.. items.Select(item => item.ProductId).Distinct()];
        Dictionary<Guid, Product> products = await dbContext.Products
            .AsNoTracking()
            .Where(product => productIds.Contains(product.Id))
            .ToDictionaryAsync(product => product.Id, cancellationToken);

        List<Guid> missingIds = [.. productIds.Where(id => !products.ContainsKey(id))];
        if (missingIds.Count > 0)
        {
            return new OrderItemsResult(
                [],
                OrderError.ProductNotFound,
                $"Products not found: {string.Join(", ", missingIds)}");
        }

        foreach (OrderItem item in items)
        {
            Product product = products[item.ProductId];
            item.Id = Guid.CreateVersion7();
            item.ProductType = product.Type;
            item.ProductName = product.Name;
            item.UnitPrice = product.Price;
            item.StartsAt = item.StartsAt.ToUniversalTime();
            item.TotalPrice = OrderItemPricing.TotalPrice(product.Type, product.Price, item.Passengers);
        }

        return null;
    }
}
