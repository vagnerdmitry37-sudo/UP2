using UP.Domain.Languages;

namespace UP.Application.Languages;

public sealed record LanguagesPage(IReadOnlyList<Language> Items, int TotalRecords);
