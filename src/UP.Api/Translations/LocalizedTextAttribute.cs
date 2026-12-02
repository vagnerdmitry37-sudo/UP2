using System.ComponentModel.DataAnnotations;

namespace UP.Api.Translations;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
internal sealed class LocalizedTextAttribute(int maxLength) : ValidationAttribute
{
    public int MaxLength { get; } = maxLength;

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not IReadOnlyDictionary<string, string> texts)
        {
            return ValidationResult.Success;
        }

        if (texts.Values.Any(string.IsNullOrWhiteSpace))
        {
            return new ValidationResult(
                $"Leave out languages without text in {validationContext.DisplayName}.",
                [validationContext.MemberName ?? validationContext.DisplayName]);
        }

        return texts.Values.Any(text => text.Length > MaxLength)
            ? new ValidationResult(
                $"Use {MaxLength} characters or fewer in {validationContext.DisplayName}.",
                [validationContext.MemberName ?? validationContext.DisplayName])
            : ValidationResult.Success;
    }
}
