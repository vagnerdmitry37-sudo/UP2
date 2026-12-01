using UP.Domain.Languages;

namespace UP.Domain.Products;

public sealed class ProductTranslation
{
    public Guid ProductId { get; set; }

    public Guid LanguageId { get; set; }

    public Language? Language { get; set; }

    public string Name { get; set; } = string.Empty;

    public string ShortDescription { get; set; } = string.Empty;

    public string SeoDescription { get; set; } = string.Empty;

    public TransferRoute? Route { get; set; }
}
