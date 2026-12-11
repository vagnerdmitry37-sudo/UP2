using UP.Domain.ContentLanguages;

namespace UP.Application.ContentLanguages;

public sealed record CreateContentLanguagesResult(IReadOnlyList<ContentLanguage> Created, IReadOnlyList<string> TakenCodes);
