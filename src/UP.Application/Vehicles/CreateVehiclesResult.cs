using UP.Domain.Vehicles;

namespace UP.Application.Vehicles;

public sealed record CreateVehiclesResult(
    IReadOnlyList<Vehicle> Created,
    VehicleTranslationsError? TranslationsError);
