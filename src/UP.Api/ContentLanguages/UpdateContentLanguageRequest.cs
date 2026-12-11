using System.ComponentModel.DataAnnotations;

namespace UP.Api.ContentLanguages;

public sealed record UpdateContentLanguageRequest(
    Guid Id,
    [Required, MaxLength(100)] string Name,
    [Required, MaxLength(100)] string NativeName);
