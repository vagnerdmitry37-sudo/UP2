using UP.Domain.Customers;
using UP.Domain.Ordering;

namespace UP.Domain.Orders;

public sealed class Order : ISortable
{
    public Guid Id { get; set; }

    public int SortOrder { get; set; }

    public string Number { get; set; } = string.Empty;

    public OrderStatus Status { get; set; }

    public Guid? CustomerId { get; set; }

    public Customer? Customer { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public decimal TotalPrice { get; set; }

    public string CurrencyCode { get; set; } = string.Empty;

    public List<OrderItem> Items { get; set; } = [];
}
