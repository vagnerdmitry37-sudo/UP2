using UP.Domain.Ordering;
using UP.Domain.Orders;

namespace UP.Domain.Customers;

public sealed class Customer : ISortable
{
    public Guid Id { get; set; }

    public int SortOrder { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public List<Order> Orders { get; set; } = [];
}
