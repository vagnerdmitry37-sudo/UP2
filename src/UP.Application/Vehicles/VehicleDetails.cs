using UP.Application.Images;
using UP.Domain.Vehicles;

namespace UP.Application.Vehicles;

public sealed record VehicleDetails(Vehicle Vehicle, IReadOnlyList<PublicImage> Images);
