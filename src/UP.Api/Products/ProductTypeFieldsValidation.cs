using System.ComponentModel.DataAnnotations;

using UP.Domain.Products;

namespace UP.Api.Products;

internal static class ProductTypeFieldsValidation
{
    public static IEnumerable<ValidationResult> Validate(
        ProductType type,
        IReadOnlyList<DayOfWeek> availableDays,
        IReadOnlyList<Guid> meetingPointIds,
        IReadOnlyList<Guid> vehicleIds)
    {
        if (availableDays.Any(day => !Enum.IsDefined(day)))
        {
            yield return new ValidationResult(
                "Each available day must be a day of the week.",
                ["AvailableDays"]);
        }

        if (availableDays.Distinct().Count() != availableDays.Count)
        {
            yield return new ValidationResult(
                "Each available day can appear only once.",
                ["AvailableDays"]);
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
