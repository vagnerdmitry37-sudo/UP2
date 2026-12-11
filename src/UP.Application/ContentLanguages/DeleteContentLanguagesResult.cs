namespace UP.Application.ContentLanguages;

public sealed record DeleteContentLanguagesResult(
    IReadOnlyList<Guid> MissingIds,
    string? DefaultCode,
    IReadOnlyList<string> CodesInTranslations);
