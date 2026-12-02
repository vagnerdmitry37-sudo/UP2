using System.ComponentModel.DataAnnotations;

using UP.Domain.Products;

namespace UP.Api.Products;

internal static class ProductTypeFieldsValidation
{
    public static IEnumerable<ValidationResult> Validate(
        ProductType type,
        IndividualTransferRequest? individualTransfer,
        IReadOnlyList<Guid> meetingPointIds)
    {
        bool isIndividualTransfer = type == ProductType.IndividualTransfer;

        if (isIndividualTransfer && individualTransfer is null)
        {
            yield return new ValidationResult(
                "Individual transfer fields are required for this product type.",
                ["IndividualTransfer"]);
        }

        if (!isIndividualTransfer && individualTransfer is not null)
        {
            yield return new ValidationResult(
                "Individual transfer fields are allowed only for individual transfers.",
                ["IndividualTransfer"]);
        }

        if (meetingPointIds.Distinct().Count() != meetingPointIds.Count)
        {
            yield return new ValidationResult(
                "Each meeting point can appear only once.",
                ["MeetingPointIds"]);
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
