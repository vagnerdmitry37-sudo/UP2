namespace UP.Application.Vehicles;

public sealed record DeleteVehiclesResult(IReadOnlyList<Guid> MissingIds, IReadOnlyList<Guid> IdsInProducts);
