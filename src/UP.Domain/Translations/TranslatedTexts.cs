namespace UP.Domain.Translations;

public static class TranslatedTexts
{
    public static string InLanguage(Dictionary<string, string> text, string languageCode) =>
        text.GetValueOrDefault(languageCode) ?? string.Empty;
}
