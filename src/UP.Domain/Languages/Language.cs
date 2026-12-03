using UP.Domain.Ordering;

namespace UP.Domain.Languages;

public sealed class Language : ISortable
{
    public Guid Id { get; set; }

    public int SortOrder { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string NativeName { get; set; } = string.Empty;

    public bool IsDefault { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
