using UP.Domain.Ordering;
using UP.Domain.Products;

namespace UP.Domain.Orders;

public sealed class OrderItem : ISortable
{
    public Guid Id { get; set; }

    public int SortOrder { get; set; }

    public Guid OrderId { get; set; }

    public Guid ProductId { get; set; }

    public ProductType ProductType { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }

    public DateOnly DepartureDate { get; set; }

    public TimeOnly DepartureTime { get; set; }

    public DateTimeOffset StartsAt { get; set; }

    public int Passengers { get; set; }

    public Guid? MeetingPointId { get; set; }

    public string PickupAddress { get; set; } = string.Empty;

    public string DropoffAddress { get; set; } = string.Empty;

    public string Notes { get; set; } = string.Empty;

    public decimal TotalPrice { get; set; }
}
