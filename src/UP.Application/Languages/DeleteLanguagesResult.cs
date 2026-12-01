namespace UP.Application.Languages;

public sealed record DeleteLanguagesResult(
    IReadOnlyList<Guid> MissingIds,
    string? DefaultCode,
    IReadOnlyList<string> CodesInTranslations);
