using UP.Domain.Ordering;

namespace UP.Domain.Products;

public sealed class PlanStep : ISortable
{
    public Guid Id { get; set; }

    public Guid ProductId { get; set; }

    public int SortOrder { get; set; }

    public string Icon { get; set; } = string.Empty;

    public int? DurationMinutes { get; set; }

    public Dictionary<string, string> Title { get; set; } = [];

    public Dictionary<string, string> Description { get; set; } = [];

    public IEnumerable<Dictionary<string, string>> RequiredTexts() => [Title];

    public IEnumerable<Dictionary<string, string>> Texts() => [Title, Description];
}
