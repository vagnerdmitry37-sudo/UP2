namespace UP.Api.Languages;

public sealed record LanguageResponse(
    Guid Id,
    string Code,
    string Name,
    string NativeName,
    bool IsDefault,
    DateTimeOffset CreatedAt);
