using System.ComponentModel.DataAnnotations;

namespace UP.Api.Products.Schedules;

public sealed record GetDeparturesRequest([Required] DateOnly From, [Required] DateOnly To) : IValidatableObject
{
    public const int MaxDays = 366;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (To < From)
        {
            yield return new ValidationResult("The range must end on or after its start.", [nameof(To)]);
        }
        else if (To.DayNumber - From.DayNumber >= MaxDays)
        {
            yield return new ValidationResult($"The range can cover at most {MaxDays} days.", [nameof(To)]);
        }
    }
}
