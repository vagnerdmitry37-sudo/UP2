using UP.Domain.Ordering;

namespace UP.Domain.MeetingPoints;

public sealed class MeetingPoint : ISortable
{
    public Guid Id { get; set; }

    public int SortOrder { get; set; }

    public Dictionary<string, string> Name { get; set; } = [];

    public Dictionary<string, string> Description { get; set; } = [];

    public string MapUrl { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public IEnumerable<Dictionary<string, string>> RequiredTexts() => [Name];

    public IEnumerable<Dictionary<string, string>> Texts() => [Name, Description];
}
