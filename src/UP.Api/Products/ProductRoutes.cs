namespace UP.Api.Products;

internal static class ProductRoutes
{
    public const string Base = "api/products";

    public const string ById = "{id:guid}";

    public const string ByIds = "by-ids";

    public const string Order = "order";

    public const string Copies = "copies";

    public const string Status = "{id:guid}/status";
}
