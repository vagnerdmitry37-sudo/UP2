using System.ComponentModel.DataAnnotations;

namespace UP.Api.Languages;

public sealed record UpdateLanguageRequest(
    Guid Id,
    [Required, MaxLength(100)] string Name,
    [Required, MaxLength(100)] string NativeName);
