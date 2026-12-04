using UP.Domain.Vehicles;

namespace UP.Application.Vehicles;

public interface IVehicleService
{
    Task<CreateVehiclesResult> CreateAsync(
        IReadOnlyList<Vehicle> vehicles,
        CancellationToken cancellationToken);

    Task<VehiclesPage> GetAllAsync(
        int first,
        int rows,
        string? globalFilter,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<VehicleDetails>> GetByIdsAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken);

    Task<UpdateVehiclesResult> UpdateAsync(
        IReadOnlyList<Vehicle> vehicles,
        CancellationToken cancellationToken);

    Task<DeleteVehiclesResult> DeleteAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken);

    Task<bool> MoveAsync(Guid id, Guid targetId, CancellationToken cancellationToken);
}
