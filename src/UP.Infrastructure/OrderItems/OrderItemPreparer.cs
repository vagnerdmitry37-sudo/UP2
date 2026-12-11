using Microsoft.EntityFrameworkCore;

using UP.Application.OrderItems;
using UP.Application.Orders;
using UP.Domain.Orders;
using UP.Domain.Products;
using UP.Domain.Translations;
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
        string defaultLanguageCode = await dbContext.ContentLanguages
            .Where(language => language.IsDefault)
            .Select(language => language.Code)
            .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;
        Dictionary<Guid, PricedProduct> products = await dbContext.Products
            .AsNoTracking()
            .Where(product => productIds.Contains(product.Id))
            .Select(product => new PricedProduct(
                product.Id,
                product.Type,
                product.Name,
                product.Prices
                    .Where(price => price.Currency!.IsBase)
                    .Select(price => (decimal?)price.Amount)
                    .FirstOrDefault()))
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
            PricedProduct product = products[item.ProductId];
            decimal unitPrice = product.BasePrice
                ?? throw new InvalidOperationException($"Product {product.Id} has no price in the base currency.");
            item.Id = Guid.CreateVersion7();
            item.ProductType = product.Type;
            item.ProductName = TranslatedTexts.InLanguage(product.Name, defaultLanguageCode);
            item.UnitPrice = unitPrice;
            item.StartsAt = item.StartsAt.ToUniversalTime();
            item.TotalPrice = OrderItemPricing.TotalPrice(product.Type, unitPrice, item.Passengers);
        }

        return null;
    }

    private sealed record PricedProduct(Guid Id, ProductType Type, Dictionary<string, string> Name, decimal? BasePrice);
}
