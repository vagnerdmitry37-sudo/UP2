using UP.Api.Images;

namespace UP.Api.Vehicles;

public sealed record VehicleDetailsResponse(
    Guid Id,
    Dictionary<string, string> Name,
    Dictionary<string, string> Description,
    int PassengerCapacity,
    int LargeSuitcases,
    int SmallSuitcases,
    IReadOnlyList<ImageResponse> Images);
