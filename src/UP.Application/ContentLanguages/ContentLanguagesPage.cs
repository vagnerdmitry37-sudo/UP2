using UP.Domain.ContentLanguages;

namespace UP.Application.ContentLanguages;

public sealed record ContentLanguagesPage(IReadOnlyList<ContentLanguage> Items, int TotalRecords);
