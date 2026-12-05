using System.ComponentModel.DataAnnotations;

using UP.Domain.Products;

namespace UP.Api.Products;

internal static class ProductTypeFieldsValidation
{
    public static IEnumerable<ValidationResult> Validate(
        ProductType type,
        IReadOnlyList<ProductDepartureRequest> departures,
        IReadOnlyList<Guid> meetingPointIds,
        IReadOnlyList<Guid> vehicleIds)
    {
        if (departures.Any(departure => !Enum.IsDefined(departure.Day)))
        {
            yield return new ValidationResult(
                "Each departure day must be a day of the week.",
                ["Departures"]);
        }

        if (departures.DistinctBy(departure => departure.Day).Count() != departures.Count)
        {
            yield return new ValidationResult(
                "Each day can have only one departure.",
                ["Departures"]);
        }

        if (meetingPointIds.Distinct().Count() != meetingPointIds.Count)
        {
            yield return new ValidationResult(
                "Each meeting point can appear only once.",
                ["MeetingPointIds"]);
        }

        if (vehicleIds.Distinct().Count() != vehicleIds.Count)
        {
            yield return new ValidationResult(
                "Each vehicle can appear only once.",
                ["VehicleIds"]);
        }

        if (ProductTypeRules.MaxMeetingPoints(type) is { } maxMeetingPoints
            && meetingPointIds.Count > maxMeetingPoints)
        {
            yield return new ValidationResult(
                $"This product type can have at most {maxMeetingPoints} meeting point.",
                ["MeetingPointIds"]);
        }
    }
}
