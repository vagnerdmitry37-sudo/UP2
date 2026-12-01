namespace UP.Application.Products;

public sealed record ProductTranslationsError(
    IReadOnlyList<string> UnknownLanguageCodes,
    string? DefaultLanguageCode,
    IReadOnlyList<string> IncompleteLanguageCodes);
