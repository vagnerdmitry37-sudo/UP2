namespace UP.Api.ContentLanguages;

public sealed record ContentLanguagesPageResponse(IReadOnlyList<ContentLanguageResponse> Items, int TotalRecords);
