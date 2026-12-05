namespace UP.Domain.Products;

public sealed class ProductDeparture
{
    public DayOfWeek Day { get; set; }

    public TimeOnly? StartTime { get; set; }
}
