using UP.Domain.MeetingPoints;

namespace UP.Domain.Products;

public sealed class ProductMeetingPoint
{
    public Guid ProductId { get; set; }

    public Guid MeetingPointId { get; set; }

    public MeetingPoint? MeetingPoint { get; set; }

    public int SortOrder { get; set; }
}
