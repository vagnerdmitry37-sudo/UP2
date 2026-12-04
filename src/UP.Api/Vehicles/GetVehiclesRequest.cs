using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Mvc;

namespace UP.Api.Vehicles;

public sealed record GetVehiclesRequest(
    [property: FromQuery(Name = "first")][Range(0, int.MaxValue)] int First = 0,
    [property: FromQuery(Name = "rows")][Range(1, GetVehiclesRequest.MaxRows)] int Rows = GetVehiclesRequest.DefaultRows,
    [property: FromQuery(Name = "globalFilter")][MaxLength(200)] string? GlobalFilter = null)
{
    public const int DefaultRows = 50;
    public const int MaxRows = 200;
}
