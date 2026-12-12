using Microsoft.EntityFrameworkCore;

using UP.Application.OrderItems;
using UP.Application.Orders;
using UP.Domain.Orders;
using UP.Infrastructure.Ordering;
using UP.Infrastructure.Persistence;

namespace UP.Infrastructure.OrderItems;

internal sealed class OrderItemService(AppDbContext dbContext, TimeProvider timeProvider) : IOrderItemService
{
    public async Task<OrderItemsPage?> GetAllAsync(
        Guid orderId,
        int first,
        int rows,
        CancellationToken cancellationToken)
    {
        if (!await dbContext.Orders.AnyAsync(order => order.Id == orderId, cancellationToken))
        {
            return null;
        }

        IQueryable<OrderItem> orderItems = dbContext.Set<OrderItem>()
            .AsNoTracking()
            .Where(item => item.OrderId == orderId);
        int totalRecords = await orderItems.CountAsync(cancellationToken);
        List<OrderItem> items = await orderItems
            .OrderBy(item => item.SortOrder)
            .ThenBy(item => item.Id)
            .Skip(first)
            .Take(rows)
            .ToListAsync(cancellationToken);

        return new OrderItemsPage(items, totalRecords);
    }

    public Task<bool> MoveAsync(Guid orderId, Guid id, Guid targetId, CancellationToken cancellationToken) =>
        SortOrdering.MoveAsync(
            dbContext,
            dbContext.Set<OrderItem>().Where(item => item.OrderId == orderId),
            id,
            targetId,
            cancellationToken);

    public async Task<IReadOnlyList<OrderItem>?> GetByIdsAsync(
        Guid orderId,
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken)
    {
        if (!await dbContext.Orders.AnyAsync(order => order.Id == orderId, cancellationToken))
        {
            return null;
        }

        List<OrderItem> items = await dbContext.Set<OrderItem>()
            .AsNoTracking()
            .Where(item => item.OrderId == orderId && ids.Contains(item.Id))
            .ToListAsync(cancellationToken);

        return [.. ids.Select(id => items.Find(item => item.Id == id)).OfType<OrderItem>()];
    }

    public async Task<OrderItemsResult> CreateAsync(
        Guid orderId,
        IReadOnlyList<OrderItem> items,
        CancellationToken cancellationToken)
    {
        Order? order = await LoadOrderAsync(orderId, cancellationToken);
        if (order is null)
        {
            return OrderNotFound(orderId);
        }

        OrderItemsResult? itemsError = await OrderItemPreparer.PrepareAsync(
            dbContext,
            items,
            timeProvider.GetUtcNow(),
            cancellationToken);
        if (itemsError is not null)
        {
            return itemsError;
        }

        int sortOrder = order.Items.Select(item => item.SortOrder).DefaultIfEmpty(-1).Max() + 1;
        foreach (OrderItem item in items)
        {
            item.SortOrder = sortOrder++;
        }

        order.Items.AddRange(items);
        order.TotalPrice = order.Items.Sum(item => item.TotalPrice);

        await dbContext.SaveChangesAsync(cancellationToken);

        return new OrderItemsResult(items);
    }

    public async Task<OrderItemsResult> UpdateAsync(
        Guid orderId,
        IReadOnlyList<OrderItem> items,
        CancellationToken cancellationToken)
    {
        Order? order = await LoadOrderAsync(orderId, cancellationToken);
        if (order is null)
        {
            return OrderNotFound(orderId);
        }

        List<Guid> missingIds = [.. items
            .Select(item => item.Id)
            .Where(id => !order.Items.Exists(orderItem => orderItem.Id == id))];
        if (missingIds.Count > 0)
        {
            return ItemsNotFound(missingIds);
        }

        List<OrderItem> existingItems = [.. items.Select(item => order.Items.First(orderItem => orderItem.Id == item.Id))];

        OrderItemsResult? itemsError = await OrderItemPreparer.PrepareAsync(
            dbContext,
            items,
            timeProvider.GetUtcNow(),
            cancellationToken);
        if (itemsError is not null)
        {
            return itemsError;
        }

        for (int index = 0; index < items.Count; index++)
        {
            OrderItem item = items[index];
            OrderItem existingItem = existingItems[index];
            existingItem.ProductId = item.ProductId;
            existingItem.ProductType = item.ProductType;
            existingItem.ProductName = item.ProductName;
            existingItem.UnitPrice = item.UnitPrice;
            existingItem.DepartureDate = item.DepartureDate;
            existingItem.DepartureTime = item.DepartureTime;
            existingItem.StartsAt = item.StartsAt;
            existingItem.Passengers = item.Passengers;
            existingItem.MeetingPointId = item.MeetingPointId;
            existingItem.PickupAddress = item.PickupAddress;
            existingItem.DropoffAddress = item.DropoffAddress;
            existingItem.Notes = item.Notes;
            existingItem.TotalPrice = item.TotalPrice;
        }

        order.TotalPrice = order.Items.Sum(item => item.TotalPrice);

        await dbContext.SaveChangesAsync(cancellationToken);

        return new OrderItemsResult(existingItems);
    }

    public async Task<OrderItemsResult> DeleteAsync(
        Guid orderId,
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken)
    {
        Order? order = await LoadOrderAsync(orderId, cancellationToken);
        if (order is null)
        {
            return OrderNotFound(orderId);
        }

        List<Guid> missingIds = [.. ids.Where(id => !order.Items.Exists(item => item.Id == id))];
        if (missingIds.Count > 0)
        {
            return ItemsNotFound(missingIds);
        }

        order.Items.RemoveAll(item => ids.Contains(item.Id));
        order.TotalPrice = order.Items.Sum(item => item.TotalPrice);

        await dbContext.SaveChangesAsync(cancellationToken);

        return new OrderItemsResult([]);
    }

    private Task<Order?> LoadOrderAsync(Guid orderId, CancellationToken cancellationToken) =>
        dbContext.Orders
            .Include(order => order.Items)
            .SingleOrDefaultAsync(order => order.Id == orderId, cancellationToken);

    private static OrderItemsResult OrderNotFound(Guid orderId) =>
        new([], OrderError.OrderNotFound, $"Order {orderId} not found.");

    private static OrderItemsResult ItemsNotFound(List<Guid> missingIds) =>
        new([], OrderError.ItemNotFound, $"Order items not found: {string.Join(", ", missingIds)}");
}
