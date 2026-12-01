namespace UP.Application.Products;

public sealed record ProductTranslationsError(
    IReadOnlyList<string> MissingLanguageIds,
    string? DefaultLanguageCode,
    IReadOnlyList<string> IncompleteLanguageCodes);
