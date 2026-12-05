using Riok.Mapperly.Abstractions;

using UP.Api.MeetingPoints;
using UP.Api.ProductPlanSteps;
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
        Product product = NewProduct(request.Type);
        product.Status = request.Status;
        product.DurationMinutes = request.DurationMinutes;
        product.Departures = ToDepartures(request.Departures);
        product.Name = request.Name;
        product.SeoDescription = request.SeoDescription;
        product.ShortDescription = request.ShortDescription;
        product.Description = ProductRichTextHtml.Sanitize(request.Description);
        product.Included = ProductRichTextHtml.Sanitize(request.Included);
        product.NotIncluded = ProductRichTextHtml.Sanitize(request.NotIncluded);
        product.From = request.From;
        product.To = request.To;
        product.Prices = [.. request.Prices.Select(price => price.ToPrice())];
        product.MeetingPoints = ToMeetingPointLinks(request.MeetingPointIds);
        product.Vehicles = ToVehicleLinks(request.VehicleIds);
        return product;
    }

    public static Product ToProduct(this UpdateProductRequest request)
    {
        Product product = NewProduct(request.Type);
        product.Id = request.Id;
        product.Status = request.Status;
        product.DurationMinutes = request.DurationMinutes;
        product.Departures = ToDepartures(request.Departures);
        product.Name = request.Name;
        product.SeoDescription = request.SeoDescription;
        product.ShortDescription = request.ShortDescription;
        product.Description = ProductRichTextHtml.Sanitize(request.Description);
        product.Included = ProductRichTextHtml.Sanitize(request.Included);
        product.NotIncluded = ProductRichTextHtml.Sanitize(request.NotIncluded);
        product.From = request.From;
        product.To = request.To;
        product.Prices = [.. request.Prices.Select(price => price.ToPrice())];
        product.MeetingPoints = ToMeetingPointLinks(request.MeetingPointIds);
        product.Vehicles = ToVehicleLinks(request.VehicleIds);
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
        product.Status,
        TranslatedTexts.InLanguage(product.Name, languageCode),
        TranslatedTexts.InLanguage(product.SeoDescription, languageCode),
        TranslatedTexts.InLanguage(product.ShortDescription, languageCode),
        ToPriceResponses(product.Prices),
        thumbnailUrl);

    private static Product NewProduct(ProductType type) => type switch
    {
        ProductType.GroupExcursion => new GroupExcursion(),
        ProductType.IndividualExcursion => new IndividualExcursion(),
        ProductType.GroupTransfer => new GroupTransfer(),
        ProductType.IndividualTransfer => new IndividualTransfer(),
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };

    private static List<ProductDeparture> ToDepartures(IReadOnlyList<ProductDepartureRequest> departures) =>
    [
        .. WeekDays.MondayFirst
            .SelectMany(day => departures.Where(departure => departure.Day == day))
            .Select(departure => new ProductDeparture { Day = departure.Day, StartTime = departure.StartTime }),
    ];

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

    private static IReadOnlyList<ProductPlanStepResponse> ToPlanStepResponses(List<ProductPlanStep> steps) =>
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
