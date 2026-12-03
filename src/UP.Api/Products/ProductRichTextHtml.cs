using AngleSharp.Html.Dom;

using Ganss.Xss;

namespace UP.Api.Products;

internal static class ProductRichTextHtml
{
    private static readonly HashSet<string> TagsWithoutReadableText = new(
        ["script", "style", "template", "noscript", "iframe", "object", "textarea", "select", "title"],
        StringComparer.OrdinalIgnoreCase);

    private static readonly HtmlSanitizer Sanitizer = CreateSanitizer();

    public static Dictionary<string, string> Sanitize(Dictionary<string, string> texts)
    {
        Dictionary<string, string> sanitizedTexts = [];

        foreach ((string languageCode, string html) in texts)
        {
            IHtmlDocument document = Sanitizer.SanitizeDom(html);
            if (!string.IsNullOrWhiteSpace(document.Body!.TextContent))
            {
                sanitizedTexts[languageCode] = document.Body.InnerHtml;
            }
        }

        return sanitizedTexts;
    }

    private static HtmlSanitizer CreateSanitizer()
    {
        HtmlSanitizer sanitizer = new(new HtmlSanitizerOptions
        {
            AllowedTags = new HashSet<string>(["h3", "p", "br"], StringComparer.OrdinalIgnoreCase),
            AllowedAttributes = new HashSet<string>(StringComparer.OrdinalIgnoreCase),
            AllowedCssProperties = new HashSet<string>(StringComparer.OrdinalIgnoreCase),
            AllowedSchemes = new HashSet<string>(StringComparer.OrdinalIgnoreCase),
            AllowedAtRules = new HashSet<AngleSharp.Css.Dom.CssRuleType>(),
        })
        {
            KeepChildNodes = true,
        };

        sanitizer.RemovingTag += (_, removal) =>
        {
            if (TagsWithoutReadableText.Contains(removal.Tag.LocalName))
            {
                removal.Tag.InnerHtml = string.Empty;
            }
        };

        return sanitizer;
    }
}
