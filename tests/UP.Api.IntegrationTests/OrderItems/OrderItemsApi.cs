using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using UP.Api.IntegrationTests.Orders;
using UP.Api.OrderItems;

namespace UP.Api.IntegrationTests.OrderItems;

internal static class OrderItemsApi
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public static Task<HttpResponseMessage> CreateOrderItemsAsync(
        this HttpClient client,
        Guid orderId,
        string? accessToken,
        params object[] items) =>
        client.SendOrderItemRequestAsync(HttpMethod.Post, ItemsRoute(orderId), accessToken, items);

    public static Task<HttpResponseMessage> GetOrderItemsAsync(
        this HttpClient client,
        Guid orderId,
        string? accessToken,
        string query = "") =>
        client.SendOrderItemRequestAsync(
            HttpMethod.Get,
            query.Length == 0 ? ItemsRoute(orderId) : $"{ItemsRoute(orderId)}?{query}",
            accessToken);

    public static Task<HttpResponseMessage> GetOrderItemsByIdsAsync(
        this HttpClient client,
        Guid orderId,
        string? accessToken,
        params Guid[] ids) =>
        client.SendOrderItemRequestAsync(
            HttpMethod.Get,
            $"{ItemsRoute(orderId)}/by-ids?{IdsQuery(ids)}",
            accessToken);

    public static Task<HttpResponseMessage> UpdateOrderItemsAsync(
        this HttpClient client,
        Guid orderId,
        string? accessToken,
        params object[] items) =>
        client.SendOrderItemRequestAsync(HttpMethod.Put, ItemsRoute(orderId), accessToken, items);

    public static Task<HttpResponseMessage> DeleteOrderItemsAsync(
        this HttpClient client,
        Guid orderId,
        string? accessToken,
        params Guid[] ids) =>
        client.SendOrderItemRequestAsync(HttpMethod.Delete, $"{ItemsRoute(orderId)}?{IdsQuery(ids)}", accessToken);

    public static async Task<IReadOnlyList<OrderItemResponse>> ReadOrderItemsAsync(this HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<IReadOnlyList<OrderItemResponse>>(JsonOptions, CancellationToken)
        ?? throw new InvalidOperationException("Response has no order items.");

    public static async Task<OrderItemsPageResponse> ReadOrderItemsPageAsync(this HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<OrderItemsPageResponse>(JsonOptions, CancellationToken)
        ?? throw new InvalidOperationException("Response has no order items page.");

    private static string ItemsRoute(Guid orderId) => $"{OrdersApi.OrdersRoute}/{orderId}/items";

    private static string IdsQuery(Guid[] ids) => string.Join("&", ids.Select(id => $"ids={id}"));

    private static async Task<HttpResponseMessage> SendOrderItemRequestAsync(
        this HttpClient client,
        HttpMethod method,
        string route,
        string? accessToken,
        object? body = null)
    {
        using var request = new HttpRequestMessage(method, route);

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return await client.SendAsync(request, CancellationToken);
    }
}
