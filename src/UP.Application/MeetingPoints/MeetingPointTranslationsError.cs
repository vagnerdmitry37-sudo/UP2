namespace UP.Application.MeetingPoints;

public sealed record MeetingPointTranslationsError(
    IReadOnlyList<string> UnknownLanguageCodes,
    string? DefaultLanguageCode,
    IReadOnlyList<string> IncompleteLanguageCodes);
