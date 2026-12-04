using System.ComponentModel.DataAnnotations;

using UP.Api.Translations;

namespace UP.Api.ProductPlanSteps;

public sealed record UpdateProductPlanStepRequest(
    Guid Id,
    [Required, MaxLength(50), RegularExpression("^[a-z0-9-]+$")] string Icon,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    [Required, LocalizedText(200)] Dictionary<string, string> Title,
    [Required, LocalizedText(2000)] Dictionary<string, string> Description)
    : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndTime is not null && StartTime is null)
        {
            yield return new ValidationResult("Enter a start time before an end time.", [nameof(StartTime)]);
        }

        if (EndTime <= StartTime)
        {
            yield return new ValidationResult("The end time must be later than the start time.", [nameof(EndTime)]);
        }
    }
}
