namespace UP.Application.Vehicles;

public sealed record VehicleTranslationsError(
    IReadOnlyList<string> UnknownLanguageCodes,
    string? DefaultLanguageCode,
    IReadOnlyList<string> IncompleteLanguageCodes);
