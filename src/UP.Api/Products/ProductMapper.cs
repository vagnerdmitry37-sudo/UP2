using Riok.Mapperly.Abstractions;

using UP.Application.Products;
using UP.Domain.Products;

namespace UP.Api.Products;

[Mapper]
internal static partial class ProductMapper
{
    public static Product ToProduct(this CreateProductRequest request)
    {
        Product product = NewProduct(request.Type, request.IndividualTransfer);
        product.Status = request.Status;
        product.Name = request.Name;
        product.SeoDescription = request.SeoDescription;
        product.ShortDescription = request.ShortDescription;
        product.Plan = ProductPlanHtml.Sanitize(request.Plan);
        product.Prices = [.. request.Prices.Select(price => price.ToPrice())];
        return product;
    }

    public static Product ToProduct(this UpdateProductRequest request)
    {
        Product product = NewProduct(request.Type, request.IndividualTransfer);
        product.Id = request.Id;
        product.Status = request.Status;
        product.Name = request.Name;
        product.SeoDescription = request.SeoDescription;
        product.ShortDescription = request.ShortDescription;
        product.Plan = ProductPlanHtml.Sanitize(request.Plan);
        product.Prices = [.. request.Prices.Select(price => price.ToPrice())];
        return product;
    }

    [MapNestedProperties(nameof(ProductDetails.Product))]
    [MapProperty(
        nameof(ProductDetails.Product),
        nameof(ProductDetailsResponse.IndividualTransfer),
        Use = nameof(ToIndividualTransferResponse))]
    public static partial ProductDetailsResponse ToResponse(this ProductDetails details);

    public static partial IReadOnlyList<ProductDetailsResponse> ToResponses(this IReadOnlyList<ProductDetails> products);

    public static ProductsQuery ToQuery(this GetProductsRequest request, bool publishedOnly) => new(
        request.First,
        request.Rows,
        request.SortField,
        request.SortOrder,
        request.GlobalFilter,
        publishedOnly);

    public static ProductsPageResponse ToResponse(this ProductsPage page) => new(
        [.. page.Items.Select(product => ToResponse(product, page.DefaultLanguageCode))],
        page.TotalRecords);

    private static ProductResponse ToResponse(Product product, string languageCode) => new(
        product.Id,
        product.Type,
        product.Status,
        ProductTexts.InLanguage(product.Name, languageCode),
        ProductTexts.InLanguage(product.SeoDescription, languageCode),
        ProductTexts.InLanguage(product.ShortDescription, languageCode),
        ToPriceResponses(product.Prices));

    private static Product NewProduct(ProductType type, IndividualTransferRequest? individualTransfer) => type switch
    {
        ProductType.GroupExcursion => new GroupExcursion(),
        ProductType.IndividualExcursion => new IndividualExcursion(),
        ProductType.GroupTransfer => new GroupTransfer(),
        ProductType.IndividualTransfer => new IndividualTransfer
        {
            From = individualTransfer!.From,
            To = individualTransfer.To,
        },
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };

    private static IndividualTransferResponse? ToIndividualTransferResponse(Product product) =>
        product is IndividualTransfer transfer ? new IndividualTransferResponse(transfer.From, transfer.To) : null;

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
}
