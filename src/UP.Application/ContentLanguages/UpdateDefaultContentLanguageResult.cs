using UP.Domain.ContentLanguages;

namespace UP.Application.ContentLanguages;

public sealed record UpdateDefaultContentLanguageResult(
    ContentLanguage? DefaultLanguage,
    IReadOnlyList<string> ProductNamesWithoutTranslation,
    IReadOnlyList<string> MeetingPointNamesWithoutTranslation,
    IReadOnlyList<string> VehicleNamesWithoutTranslation);
