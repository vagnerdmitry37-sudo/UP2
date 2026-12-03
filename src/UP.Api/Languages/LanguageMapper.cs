using Riok.Mapperly.Abstractions;

using UP.Application.Languages;
using UP.Domain.Languages;

namespace UP.Api.Languages;

[Mapper]
internal static partial class LanguageMapper
{
    [MapperIgnoreTarget(nameof(Language.Id))]
    [MapperIgnoreTarget(nameof(Language.CreatedAt))]
    [MapperIgnoreTarget(nameof(Language.IsDefault))]
    [MapperIgnoreTarget(nameof(Language.SortOrder))]
    public static partial Language ToLanguage(this CreateLanguageRequest request);

    [MapperIgnoreTarget(nameof(Language.Code))]
    [MapperIgnoreTarget(nameof(Language.CreatedAt))]
    [MapperIgnoreTarget(nameof(Language.IsDefault))]
    [MapperIgnoreTarget(nameof(Language.SortOrder))]
    public static partial Language ToLanguage(this UpdateLanguageRequest request);

    [MapperIgnoreSource(nameof(Language.SortOrder))]
    public static partial LanguageResponse ToResponse(this Language language);

    public static partial IReadOnlyList<LanguageResponse> ToResponses(this IReadOnlyList<Language> languages);

    public static partial LanguagesPageResponse ToResponse(this LanguagesPage page);
}
