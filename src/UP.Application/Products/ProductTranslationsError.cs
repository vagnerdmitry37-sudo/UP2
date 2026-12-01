namespace UP.Application.Products;

public sealed record ProductTranslationsError(IReadOnlyList<Guid> MissingLanguageIds, string? DefaultLanguageCode);
