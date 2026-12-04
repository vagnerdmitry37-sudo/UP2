using UP.Domain.Vehicles;

namespace UP.Domain.Products;

public sealed class ProductVehicle
{
    public Guid ProductId { get; set; }

    public Guid VehicleId { get; set; }

    public Vehicle? Vehicle { get; set; }

    public int SortOrder { get; set; }
}
