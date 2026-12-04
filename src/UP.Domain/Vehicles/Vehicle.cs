using UP.Domain.Ordering;

namespace UP.Domain.Vehicles;

public sealed class Vehicle : ISortable
{
    public Guid Id { get; set; }

    public int SortOrder { get; set; }

    public Dictionary<string, string> Name { get; set; } = [];

    public Dictionary<string, string> Description { get; set; } = [];

    public int PassengerCapacity { get; set; }

    public int LargeSuitcases { get; set; }

    public int SmallSuitcases { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public IEnumerable<Dictionary<string, string>> RequiredTexts() => [Name];

    public IEnumerable<Dictionary<string, string>> Texts() => [Name, Description];
}
