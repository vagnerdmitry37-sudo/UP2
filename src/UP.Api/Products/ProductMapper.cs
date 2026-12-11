using Riok.Mapperly.Abstractions;

using UP.Api.MeetingPoints;
using UP.Api.Products.KeyFields;
using UP.Api.Products.PlanSteps;
using UP.Api.Vehicles;
using UP.Application.MeetingPoints;
using UP.Application.Products;
using UP.Application.Vehicles;
using UP.Domain.Products;
using UP.Domain.Translations;

namespace UP.Api.Products;

[Mapper]
internal static partial class ProductMapper
{
    public static Product ToProduct(this CreateProductRequest request)
    {
        Product product = new()
        {
            Type = request.Type,
            Status = ProductStatus.Draft,
            Name = request.Name,
            SeoDescription = request.SeoDescription,
            ShortDescription = request.ShortDescription,
            Description = ProductRichTextHtml.Sanitize(request.Description),
            Included = ProductRichTextHtml.Sanitize(request.Included),
            NotIncluded = ProductRichTextHtml.Sanitize(request.NotIncluded),
            From = request.From,
            To = request.To,
            Prices = [.. request.Prices.Select(price => price.ToPrice())],
            MeetingPoints = ToMeetingPointLinks(request.MeetingPointIds),
            Vehicles = ToVehicleLinks(request.VehicleIds)
        };
        return product;
    }

    public static Product ToProduct(this UpdateProductRequest request)
    {
        Product product = new()
        {
            Type = request.Type,
            Id = request.Id,
            Name = request.Name,
            SeoDescription = request.SeoDescription,
            ShortDescription = request.ShortDescription,
            Description = ProductRichTextHtml.Sanitize(request.Description),
            Included = ProductRichTextHtml.Sanitize(request.Included),
            NotIncluded = ProductRichTextHtml.Sanitize(request.NotIncluded),
            From = request.From,
            To = request.To,
            Prices = [.. request.Prices.Select(price => price.ToPrice())],
            MeetingPoints = ToMeetingPointLinks(request.MeetingPointIds),
            Vehicles = ToVehicleLinks(request.VehicleIds)
        };
        return product;
    }

    [MapNestedProperties(nameof(ProductDetails.Product))]
    [MapProperty(
        nameof(ProductDetails.MeetingPoints),
        nameof(ProductDetailsResponse.MeetingPoints),
        Use = nameof(ToMeetingPointResponses))]
    [MapProperty(
        nameof(ProductDetails.Vehicles),
        nameof(ProductDetailsResponse.Vehicles),
        Use = nameof(ToVehicleResponses))]
    [MapProperty(
        new[] { nameof(ProductDetails.Product), nameof(Product.PlanSteps) },
        nameof(ProductDetailsResponse.PlanSteps),
        Use = nameof(ToPlanStepResponses))]
    public static partial ProductDetailsResponse ToResponse(this ProductDetails details);

    public static partial IReadOnlyList<ProductDetailsResponse> ToResponses(this IReadOnlyList<ProductDetails> products);

    public static ProductKeyFieldsResponse ToResponse(this ProductKeyFields keyFields) => new(
        TranslatedTexts.InLanguage(keyFields.Name, keyFields.DefaultLanguageCode),
        keyFields.Status);

    public static ProductsQuery ToQuery(this GetProductsRequest request, bool publishedOnly) => new(
        request.First,
        request.Rows,
        request.SortField,
        request.SortOrder,
        request.GlobalFilter,
        publishedOnly);

    public static ProductsPageResponse ToResponse(this ProductsPage page) => new(
        [.. page.Items.Select(product => ToResponse(product, page.DefaultLanguageCode, page.ThumbnailUrls.GetValueOrDefault(product.Id)))],
        page.TotalRecords);

    private static ProductResponse ToResponse(Product product, string languageCode, string? thumbnailUrl) => new(
        product.Id,
        product.Type,
        product.PricingType,
        product.Status,
        TranslatedTexts.InLanguage(product.Name, languageCode),
        TranslatedTexts.InLanguage(product.SeoDescription, languageCode),
        TranslatedTexts.InLanguage(product.ShortDescription, languageCode),
        ToPriceResponses(product.Prices),
        thumbnailUrl);

    private static List<ProductMeetingPoint> ToMeetingPointLinks(IReadOnlyList<Guid> meetingPointIds) =>
    [
        .. meetingPointIds.Select((meetingPointId, index) => new ProductMeetingPoint
        {
            MeetingPointId = meetingPointId,
            SortOrder = index,
        }),
    ];

    private static List<ProductVehicle> ToVehicleLinks(IReadOnlyList<Guid> vehicleIds) =>
    [
        .. vehicleIds.Select((vehicleId, index) => new ProductVehicle
        {
            VehicleId = vehicleId,
            SortOrder = index,
        }),
    ];

    private static IReadOnlyList<VehicleDetailsResponse> ToVehicleResponses(
        IReadOnlyList<VehicleDetails> vehicles) => vehicles.ToResponses();

    private static IReadOnlyList<MeetingPointDetailsResponse> ToMeetingPointResponses(
        IReadOnlyList<MeetingPointDetails> meetingPoints) => meetingPoints.ToResponses();

    private static IReadOnlyList<PlanStepResponse> ToPlanStepResponses(List<PlanStep> steps) =>
        [.. steps.OrderBy(step => step.SortOrder).ThenBy(step => step.Id).Select(step => step.ToResponse())];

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
