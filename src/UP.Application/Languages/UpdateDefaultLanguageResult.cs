using UP.Domain.Languages;

namespace UP.Application.Languages;

public sealed record UpdateDefaultLanguageResult(
    Language? DefaultLanguage,
    IReadOnlyList<string> ProductNamesWithoutTranslation,
    IReadOnlyList<string> MeetingPointNamesWithoutTranslation,
    IReadOnlyList<string> VehicleNamesWithoutTranslation);
