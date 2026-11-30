namespace UP.Api.Languages;

public sealed record LanguagesPageResponse(IReadOnlyList<LanguageResponse> Items, int TotalRecords);
