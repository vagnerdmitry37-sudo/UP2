namespace UP.Domain.Products;

public static class ProductTexts
{
    public static string InLanguage(Dictionary<string, string> text, string languageCode) =>
        text.GetValueOrDefault(languageCode) ?? string.Empty;
}
