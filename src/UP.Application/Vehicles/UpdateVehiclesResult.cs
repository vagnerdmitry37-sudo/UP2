using UP.Domain.Vehicles;

namespace UP.Application.Vehicles;

public sealed record UpdateVehiclesResult(
    IReadOnlyList<Vehicle> Updated,
    IReadOnlyList<Guid> MissingIds,
    VehicleTranslationsError? TranslationsError);
