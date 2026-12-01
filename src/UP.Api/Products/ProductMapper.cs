using Riok.Mapperly.Abstractions;

using UP.Application.Products;
using UP.Domain.Products;

namespace UP.Api.Products;

[Mapper]
internal static partial class ProductMapper
{
    [MapperIgnoreTarget(nameof(Product.Id))]
    public static partial Product ToProduct(this CreateProductRequest request);

    public static partial Product ToProduct(this UpdateProductRequest request);

    [MapperIgnoreSource(nameof(Product.Translations))]
    public static partial ProductResponse ToResponse(this Product product);

    public static partial IReadOnlyList<ProductResponse> ToResponses(this IReadOnlyList<Product> products);

    [MapNestedProperties(nameof(ProductDetails.Product))]
    public static partial ProductDetailsResponse ToResponse(this ProductDetails details);

    public static partial IReadOnlyList<ProductDetailsResponse> ToResponses(this IReadOnlyList<ProductDetails> products);

    [MapperIgnoreTarget(nameof(ProductPrice.ProductId))]
    [MapperIgnoreTarget(nameof(ProductPrice.Currency))]
    [MapperIgnoreTarget(nameof(ProductPrice.IsCalculated))]
    private static partial ProductPrice ToPrice(this ProductPriceRequest request);

    private static IReadOnlyList<ProductPriceResponse> ToPriceResponses(List<ProductPrice> prices) =>
    [
        .. prices
            .OrderByDescending(price => price.Currency!.IsBase)
            .ThenBy(price => price.Currency!.Code, StringComparer.Ordinal)
            .Select(price => new ProductPriceResponse(
                price.CurrencyId,
                price.Currency!.Code,
                price.Currency.Symbol,
                price.Amount,
                price.IsCalculated)),
    ];

    [MapperIgnoreTarget(nameof(ProductTranslation.ProductId))]
    [MapperIgnoreTarget(nameof(ProductTranslation.Language))]
    private static partial ProductTranslation ToTranslation(this ProductTranslationRequest request);

    private static IReadOnlyList<ProductTranslationResponse> ToTranslationResponses(List<ProductTranslation> translations) =>
    [
        .. translations
            .OrderBy(translation => translation.Language!.Code, StringComparer.Ordinal)
            .Select(translation => new ProductTranslationResponse(
                translation.LanguageId,
                translation.Language!.Code,
                translation.Name,
                translation.ShortDescription,
                translation.SeoDescription,
                translation.Route?.ToRouteResponse())),
    ];

    private static partial TransferRouteResponse ToRouteResponse(this TransferRoute route);

    public static partial ProductsQuery ToQuery(this GetProductsRequest request);

    public static partial ProductsPageResponse ToResponse(this ProductsPage page);
}
