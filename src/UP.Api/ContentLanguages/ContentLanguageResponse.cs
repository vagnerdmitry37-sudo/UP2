namespace UP.Api.ContentLanguages;

public sealed record ContentLanguageResponse(
    Guid Id,
    string Code,
    string Name,
    string NativeName,
    bool IsDefault,
    DateTimeOffset CreatedAt);
