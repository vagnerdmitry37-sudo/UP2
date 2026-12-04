using System.ComponentModel.DataAnnotations;

using UP.Api.Translations;

namespace UP.Api.Vehicles;

public sealed record UpdateVehicleRequest(
    Guid Id,
    [Required, LocalizedText(200)] Dictionary<string, string> Name,
    [Required, LocalizedText(2000)] Dictionary<string, string> Description,
    [Range(1, 100)] int PassengerCapacity,
    [Range(0, 100)] int LargeSuitcases,
    [Range(0, 100)] int SmallSuitcases);
