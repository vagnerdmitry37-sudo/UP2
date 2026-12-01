namespace UP.Api.Products;

public sealed record ProductTranslationResponse(
    Guid LanguageId,
    string LanguageCode,
    string Name,
    string ShortDescription,
    string SeoDescription,
    TransferRouteResponse? Route);
