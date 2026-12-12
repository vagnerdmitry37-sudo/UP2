using System.Globalization;

using Microsoft.EntityFrameworkCore;

using UP.Application.OrderItems;
using UP.Application.Orders;
using UP.Domain.Customers;
using UP.Domain.Orders;
using UP.Infrastructure.Ordering;
using UP.Infrastructure.OrderItems;
using UP.Infrastructure.Persistence;

namespace UP.Infrastructure.Orders;

internal sealed class OrderService(AppDbContext dbContext, TimeProvider timeProvider) : IOrderService
{
    private const string NextNumberSql =
        "SELECT nextval('\"" + OrderConfiguration.NumberSequenceName + "\"') AS \"Value\"";

    public async Task<CreateOrdersResult> CreateAsync(
        IReadOnlyList<Order> orders,
        CancellationToken cancellationToken)
    {
        List<Guid> customerIds = [.. orders.Select(order => order.CustomerId.GetValueOrDefault()).Distinct()];
        Dictionary<Guid, Customer> customers = await dbContext.Customers
            .Where(customer => customerIds.Contains(customer.Id))
            .ToDictionaryAsync(customer => customer.Id, cancellationToken);

        List<Guid> missingCustomerIds = [.. customerIds.Where(id => !customers.ContainsKey(id))];
        if (missingCustomerIds.Count > 0)
        {
            return new CreateOrdersResult(
                [],
                OrderError.CustomerNotFound,
                $"Customers not found: {string.Join(", ", missingCustomerIds)}");
        }

        DateTimeOffset now = timeProvider.GetUtcNow();

        OrderItemsResult? itemsError = await OrderItemPreparer.PrepareAsync(
            dbContext,
            [.. orders.SelectMany(order => order.Items)],
            now,
            cancellationToken);
        if (itemsError is not null)
        {
            return new CreateOrdersResult([], itemsError.Error, itemsError.ErrorDetail);
        }

        string baseCurrencyCode = await dbContext.Currencies
            .Where(currency => currency.IsBase)
            .Select(currency => currency.Code)
            .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;
        int sortOrder = await SortOrdering.NextSortOrderAsync(dbContext.Orders, cancellationToken);
        foreach (Order order in orders)
        {
            long sequenceValue = await dbContext.Database
                .SqlQueryRaw<long>(NextNumberSql)
                .SingleAsync(cancellationToken);

            order.Id = Guid.CreateVersion7();
            order.SortOrder = sortOrder++;
            for (int index = 0; index < order.Items.Count; index++)
            {
                order.Items[index].SortOrder = index;
            }

            order.Customer = customers[order.CustomerId.GetValueOrDefault()];
            order.Number = string.Create(CultureInfo.InvariantCulture, $"ORD-{now.Year}-{sequenceValue:D6}");
            order.Status = OrderStatus.Pending;
            order.CreatedAt = now;
            order.TotalPrice = order.Items.Sum(item => item.TotalPrice);
            order.CurrencyCode = baseCurrencyCode;
        }

        dbContext.Orders.AddRange(orders);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new CreateOrdersResult(orders);
    }

    public async Task<UpdateOrdersResult> UpdateAsync(
        IReadOnlyList<Order> orders,
        CancellationToken cancellationToken)
    {
        List<Guid> ids = [.. orders.Select(order => order.Id)];
        List<Order> existingOrders = await dbContext.Orders
            .Include(order => order.Items)
            .Include(order => order.Customer)
            .Where(order => ids.Contains(order.Id))
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
        List<Guid> missingOrderIds = [.. ids.Except(existingOrders.Select(order => order.Id))];

        if (missingOrderIds.Count > 0)
        {
            return new UpdateOrdersResult([], missingOrderIds, []);
        }

        List<Guid> customerIds = [.. orders.Select(order => order.CustomerId).OfType<Guid>().Distinct()];
        List<Customer> customers = await dbContext.Customers
            .Where(customer => customerIds.Contains(customer.Id))
            .ToListAsync(cancellationToken);
        List<Guid> missingCustomerIds = [.. customerIds.Except(customers.Select(customer => customer.Id))];

        if (missingCustomerIds.Count > 0)
        {
            return new UpdateOrdersResult([], [], missingCustomerIds);
        }

        foreach (Order existingOrder in existingOrders)
        {
            Order order = orders.First(order => order.Id == existingOrder.Id);
            existingOrder.Customer = customers.First(customer => customer.Id == order.CustomerId);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return new UpdateOrdersResult(
            [.. ids.Select(id => existingOrders.First(order => order.Id == id))],
            [],
            []);
    }

    public Task<Order?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .Include(order => order.Customer)
            .SingleOrDefaultAsync(order => order.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Order>> GetByIdsAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken)
    {
        List<Order> orders = await dbContext.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .Include(order => order.Customer)
            .Where(order => ids.Contains(order.Id))
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        return [.. ids.Select(id => orders.Find(order => order.Id == id)).OfType<Order>()];
    }

    public async Task<OrdersPage> GetAllAsync(int first, int rows, CancellationToken cancellationToken)
    {
        int totalRecords = await dbContext.Orders.CountAsync(cancellationToken);
        List<Order> items = await dbContext.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .Include(order => order.Customer)
            .OrderBy(order => order.SortOrder)
            .ThenBy(order => order.Id)
            .Skip(first)
            .Take(rows)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        return new OrdersPage(items, totalRecords);
    }

    public Task<bool> MoveAsync(Guid id, Guid targetId, CancellationToken cancellationToken) =>
        SortOrdering.MoveAsync(dbContext, dbContext.Orders, id, targetId, cancellationToken);

    public async Task<IReadOnlyList<Guid>> DeleteAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken)
    {
        List<Order> existingOrders = await dbContext.Orders
            .Where(order => ids.Contains(order.Id))
            .ToListAsync(cancellationToken);
        List<Guid> missingIds = [.. ids.Except(existingOrders.Select(order => order.Id))];

        if (missingIds.Count > 0)
        {
            return missingIds;
        }

        dbContext.Orders.RemoveRange(existingOrders);
        await dbContext.SaveChangesAsync(cancellationToken);

        return [];
    }
}
