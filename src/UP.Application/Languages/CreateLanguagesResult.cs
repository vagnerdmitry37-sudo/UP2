using UP.Domain.Languages;

namespace UP.Application.Languages;

public sealed record CreateLanguagesResult(IReadOnlyList<Language> Created, IReadOnlyList<string> TakenCodes);
