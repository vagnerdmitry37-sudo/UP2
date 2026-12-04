namespace UP.Api.Vehicles;

public sealed record VehicleResponse(
    Guid Id,
    string Name,
    int PassengerCapacity,
    int LargeSuitcases,
    int SmallSuitcases,
    string? ThumbnailUrl);
