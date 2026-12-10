using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

using UP.Api.IntegrationTests.TestHost;

namespace UP.Api.IntegrationTests.Products;

internal static class ProductsApi
{
    public const string ProductsRoute = "api/products";

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public static JsonObject ValidProduct() => new()
    {
        ["type"] = "GroupExcursion",
        ["name"] = new JsonObject { [IntegrationTest.DefaultLanguageCode] = "Old Town Walk" },
        ["seoDescription"] = new JsonObject { [IntegrationTest.DefaultLanguageCode] = "Three hours through the historic centre" },
        ["shortDescription"] = new JsonObject(),
        ["description"] = new JsonObject(),
        ["plan"] = new JsonObject(),
        ["included"] = new JsonObject(),
        ["notIncluded"] = new JsonObject(),
        ["from"] = new JsonObject { [IntegrationTest.DefaultLanguageCode] = "Old Town Square" },
        ["to"] = new JsonObject { [IntegrationTest.DefaultLanguageCode] = "Prague Castle" },
        ["prices"] = new JsonArray(new JsonObject
        {
            ["currencyId"] = IntegrationTest.BaseCurrencyId,
            ["amount"] = 25.50m,
        }),
        ["meetingPointIds"] = new JsonArray(),
        ["vehicleIds"] = new JsonArray(),
    };

    public static Task<HttpResponseMessage> CreateProductsAsync(
        this HttpClient client,
        string? accessToken,
        params JsonObject[] products) =>
        client.SendProductsAsync(HttpMethod.Post, ProductsRoute, accessToken, products);

    public static Task<HttpResponseMessage> UpdateProductsAsync(
        this HttpClient client,
        string? accessToken,
        params JsonObject[] products) =>
        client.SendProductsAsync(HttpMethod.Put, ProductsRoute, accessToken, products);

    public static Task<HttpResponseMessage> DeleteProductsAsync(
        this HttpClient client,
        string? accessToken,
        params Guid[] ids) =>
        client.SendProductsAsync(
            HttpMethod.Delete,
            $"{ProductsRoute}?{string.Join("&", ids.Select(id => $"ids={id}"))}",
            accessToken,
            products: null);

    public static async Task PublishProductAsync(this HttpClient client, string accessToken, Guid id)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, $"{ProductsRoute}/{id}/key-fields")
        {
            Content = JsonContent.Create(new JsonObject { ["status"] = "Published" }),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        HttpResponseMessage response = await client.SendAsync(request, CancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public static Task<HttpResponseMessage> GetProductsAsync(this HttpClient client) =>
        client.GetAsync(ProductsRoute, CancellationToken);

    public static async Task<Guid> CreateProductAsync(this HttpClient client, string accessToken, JsonObject product)
    {
        HttpResponseMessage response = await client.CreateProductsAsync(accessToken, product);
        response.EnsureSuccessStatusCode();
        return (await response.ReadProductIdsAsync()).Single();
    }

    public static async Task<List<Guid>> ReadProductIdsAsync(this HttpResponseMessage response) =>
        IdsOf(await response.Content.ReadFromJsonAsync<JsonArray>(CancellationToken));

    public static async Task<List<Guid>> ReadPageProductIdsAsync(this HttpResponseMessage response)
    {
        JsonObject? page = await response.Content.ReadFromJsonAsync<JsonObject>(CancellationToken);
        return IdsOf(page?["items"]?.AsArray());
    }

    private static List<Guid> IdsOf(JsonArray? products) =>
        [.. (products ?? throw new InvalidOperationException("Response has no products."))
            .Select(product => product!["id"]!.GetValue<Guid>())];

    private static async Task<HttpResponseMessage> SendProductsAsync(
        this HttpClient client,
        HttpMethod method,
        string route,
        string? accessToken,
        JsonObject[]? products)
    {
        using var request = new HttpRequestMessage(method, route);

        if (products is not null)
        {
            request.Content = JsonContent.Create(new JsonArray([.. products]));
        }

        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return await client.SendAsync(request, CancellationToken);
    }
}
