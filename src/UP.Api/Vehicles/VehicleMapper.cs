using Riok.Mapperly.Abstractions;

using UP.Api.Images;
using UP.Application.Vehicles;
using UP.Domain.Translations;
using UP.Domain.Vehicles;

namespace UP.Api.Vehicles;

[Mapper]
internal static partial class VehicleMapper
{
    [MapperIgnoreTarget(nameof(Vehicle.Id))]
    [MapperIgnoreTarget(nameof(Vehicle.CreatedAt))]
    [MapperIgnoreTarget(nameof(Vehicle.SortOrder))]
    public static partial Vehicle ToVehicle(this CreateVehicleRequest request);

    [MapperIgnoreTarget(nameof(Vehicle.CreatedAt))]
    [MapperIgnoreTarget(nameof(Vehicle.SortOrder))]
    public static partial Vehicle ToVehicle(this UpdateVehicleRequest request);

    public static VehicleDetailsResponse ToResponse(this VehicleDetails details) => new(
        details.Vehicle.Id,
        details.Vehicle.Name,
        details.Vehicle.Description,
        details.Vehicle.PassengerCapacity,
        details.Vehicle.LargeSuitcases,
        details.Vehicle.SmallSuitcases,
        details.Images.ToResponses());

    public static IReadOnlyList<VehicleDetailsResponse> ToResponses(
        this IReadOnlyList<VehicleDetails> vehicles) =>
        [.. vehicles.Select(details => details.ToResponse())];

    public static VehiclesPageResponse ToResponse(this VehiclesPage page) => new(
        [.. page.Items.Select(vehicle => ToResponse(vehicle, page.DefaultLanguageCode, page.ThumbnailUrls.GetValueOrDefault(vehicle.Id)))],
        page.TotalRecords);

    private static VehicleResponse ToResponse(Vehicle vehicle, string languageCode, string? thumbnailUrl) => new(
        vehicle.Id,
        TranslatedTexts.InLanguage(vehicle.Name, languageCode),
        vehicle.PassengerCapacity,
        vehicle.LargeSuitcases,
        vehicle.SmallSuitcases,
        thumbnailUrl);
}
