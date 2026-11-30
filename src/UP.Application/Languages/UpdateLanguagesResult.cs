using UP.Domain.Languages;

namespace UP.Application.Languages;

public sealed record UpdateLanguagesResult(
    IReadOnlyList<Language> Updated,
    IReadOnlyList<Guid> MissingIds,
    IReadOnlyList<string> TakenCodes);
