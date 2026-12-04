using UP.Domain.Vehicles;

namespace UP.Application.Vehicles;

public sealed record VehiclesPage(
    IReadOnlyList<Vehicle> Items,
    int TotalRecords,
    string DefaultLanguageCode,
    IReadOnlyDictionary<Guid, string> ThumbnailUrls);
