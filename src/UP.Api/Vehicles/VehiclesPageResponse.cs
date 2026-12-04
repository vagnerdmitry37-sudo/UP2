namespace UP.Api.Vehicles;

public sealed record VehiclesPageResponse(IReadOnlyList<VehicleResponse> Items, int TotalRecords);
