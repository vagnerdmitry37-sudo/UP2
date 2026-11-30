using System.ComponentModel.DataAnnotations;

namespace UP.Api.Languages;

public sealed record CreateLanguageRequest(
    [Required, RegularExpression("^[a-z]{2}$")] string Code,
    [Required, MaxLength(100)] string Name,
    [Required, MaxLength(100)] string NativeName);
