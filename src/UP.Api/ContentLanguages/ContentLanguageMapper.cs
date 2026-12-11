using Riok.Mapperly.Abstractions;

using UP.Application.ContentLanguages;
using UP.Domain.ContentLanguages;

namespace UP.Api.ContentLanguages;

[Mapper]
internal static partial class ContentLanguageMapper
{
    [MapperIgnoreTarget(nameof(ContentLanguage.Id))]
    [MapperIgnoreTarget(nameof(ContentLanguage.CreatedAt))]
    [MapperIgnoreTarget(nameof(ContentLanguage.IsDefault))]
    [MapperIgnoreTarget(nameof(ContentLanguage.SortOrder))]
    public static partial ContentLanguage ToLanguage(this CreateContentLanguageRequest request);

    [MapperIgnoreTarget(nameof(ContentLanguage.Code))]
    [MapperIgnoreTarget(nameof(ContentLanguage.CreatedAt))]
    [MapperIgnoreTarget(nameof(ContentLanguage.IsDefault))]
    [MapperIgnoreTarget(nameof(ContentLanguage.SortOrder))]
    public static partial ContentLanguage ToLanguage(this UpdateContentLanguageRequest request);

    [MapperIgnoreSource(nameof(ContentLanguage.SortOrder))]
    public static partial ContentLanguageResponse ToResponse(this ContentLanguage language);

    public static partial IReadOnlyList<ContentLanguageResponse> ToResponses(this IReadOnlyList<ContentLanguage> languages);

    public static partial ContentLanguagesPageResponse ToResponse(this ContentLanguagesPage page);
}
