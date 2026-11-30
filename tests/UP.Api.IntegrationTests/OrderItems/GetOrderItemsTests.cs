using System.Net;

using UP.Api.IntegrationTests.Auth;
using UP.Api.IntegrationTests.Orders;
using UP.Api.IntegrationTests.TestHost;
using UP.Api.OrderItems;
using UP.Api.Orders;
using UP.Domain.Products;

namespace UP.Api.IntegrationTests.OrderItems;

public sealed class GetOrderItemsTests(ApiFactory factory) : IntegrationTest(factory)
{
    private const string Email = "seller@example.com";
    private const string Password = "correct-horse-battery";

    [Fact]
    public async Task Items_come_in_pages_ordered_by_start_time_with_the_total_count()
    {
        Product product = await SeedProductAsync();
        DateTimeOffset start = DateTimeOffset.UtcNow.AddDays(7);
        OrderResponse created = await CreateOrderAsync(
            OrdersApi.NewItem(product.Id, startsAt: start.AddHours(2)),
            OrdersApi.NewItem(product.Id, startsAt: start),
            OrdersApi.NewItem(product.Id, startsAt: start.AddHours(1)));
        string accessToken = await SignInAsync();

        HttpResponseMessage response = await Client.GetOrderItemsAsync(created.Id, accessToken, "first=1&rows=1");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        OrderItemsPageResponse page = await response.ReadOrderItemsPageAsync();
        page.TotalRecords.ShouldBe(3);
        page.Items.ShouldHaveSingleItem().StartsAt.ShouldBe(start.AddHours(1), TimeSpan.FromMilliseconds(1));
    }

    [Fact]
    public async Task Items_by_ids_come_in_requested_order()
    {
        Product product = await SeedProductAsync();
        OrderResponse created = await CreateOrderAsync(
            OrdersApi.NewItem(product.Id, passengers: 1),
            OrdersApi.NewItem(product.Id, passengers: 2));
        Guid[] ids = [.. created.Items.Select(item => item.Id).Reverse()];
        string accessToken = await SignInAsync();

        HttpResponseMessage response = await Client.GetOrderItemsByIdsAsync(created.Id, accessToken, ids);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.ReadOrderItemsAsync()).Select(item => item.Id).ShouldBe(ids);
    }

    [Fact]
    public async Task Item_of_another_order_is_not_found_by_ids()
    {
        Product product = await SeedProductAsync();
        OrderResponse target = await CreateOrderAsync(OrdersApi.NewItem(product.Id));
        OrderResponse other = await CreateOrderAsync(OrdersApi.NewItem(product.Id));
        string accessToken = await SignInAsync();

        HttpResponseMessage response = await Client.GetOrderItemsByIdsAsync(
            target.Id,
            accessToken,
            other.Items.Single().Id);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Items_of_unknown_order_are_not_found()
    {
        string accessToken = await SignInAsync();

        HttpResponseMessage response = await Client.GetOrderItemsAsync(Guid.CreateVersion7(), accessToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private async Task<string> SignInAsync() =>
        (await Client.RegisterAndLoginAsync(Email, Password)).AccessToken;

    private async Task<OrderResponse> CreateOrderAsync(params object[] items)
    {
        HttpResponseMessage response = await Client.CreateOrderForNewCustomerAsync(await SignInAsync(), items);
        response.EnsureSuccessStatusCode();
        return await response.ReadCreatedOrderAsync();
    }

    private async Task<Product> SeedProductAsync()
    {
        var product = new Product
        {
            Id = Guid.CreateVersion7(),
            Type = ProductType.GroupExcursion,
            Name = "Group excursion",
            SeoDescription = "Seeded for an order item test",
            Prices = BasePrices(40m),
        };
        await QueryDatabaseAsync(db =>
        {
            db.Products.Add(product);
            return db.SaveChangesAsync(CancellationToken);
        });
        return product;
    }
}
