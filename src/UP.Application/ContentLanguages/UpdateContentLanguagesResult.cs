using UP.Domain.ContentLanguages;

namespace UP.Application.ContentLanguages;

public sealed record UpdateContentLanguagesResult(
    IReadOnlyList<ContentLanguage> Updated,
    IReadOnlyList<Guid> MissingIds);
