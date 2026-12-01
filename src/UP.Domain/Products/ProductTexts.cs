namespace UP.Domain.Products;

public static class ProductTexts
{
    public static string InLanguage(Dictionary<string, string> text, Guid languageId) =>
        text.GetValueOrDefault(languageId.ToString()) ?? string.Empty;
}
