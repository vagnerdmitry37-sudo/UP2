namespace UP.Domain.Ordering;

public interface ISortable
{
    Guid Id { get; }

    int SortOrder { get; set; }
}
