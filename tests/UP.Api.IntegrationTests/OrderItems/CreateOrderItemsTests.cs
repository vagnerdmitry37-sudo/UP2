using System.Net;

using Microsoft.EntityFrameworkCore;

using UP.Api.IntegrationTests.Auth;
using UP.Api.IntegrationTests.Orders;
using UP.Api.IntegrationTests.TestHost;
using UP.Api.OrderItems;
using UP.Api.Orders;
using UP.Domain.Orders;
using UP.Domain.Products;

namespace UP.Api.IntegrationTests.OrderItems;

public sealed class CreateOrderItemsTests(ApiFactory factory) : IntegrationTest(factory)
{
    private const string Email = "seller@example.com";
    private const string Password = "correct-horse-battery";

    [Fact]
    public async Task Added_item_is_priced_and_counted_in_order_total()
    {
        Product excursion = await SeedProductAsync(ProductType.GroupExcursion, 40m);
        Product transfer = await SeedProductAsync(ProductType.IndividualTransfer, 100m);
        OrderResponse created = await CreateOrderAsync(excursion.Id);
        string accessToken = (await Client.RegisterAndLoginAsync(Email, Password)).AccessToken;

        HttpResponseMessage response = await Client.CreateOrderItemsAsync(
            created.Id,
            accessToken,
            OrdersApi.NewItem(transfer.Id, passengers: 3));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        OrderItemResponse item = (await response.ReadOrderItemsAsync()).ShouldHaveSingleItem();
        item.ProductId.ShouldBe(transfer.Id);
        item.UnitPrice.ShouldBe(100m);
        item.TotalPrice.ShouldBe(100m);
        Order stored = await QueryDatabaseAsync(db => db.Orders
            .AsNoTracking()
            .Include(storedOrder => storedOrder.Items)
            .SingleAsync(storedOrder => storedOrder.Id == created.Id, CancellationToken));
        stored.TotalPrice.ShouldBe(180m);
        stored.Items.Select(storedItem => storedItem.Id).ShouldContain(item.Id);
        stored.Items.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Several_items_are_added_in_one_request_and_counted_once_in_order_total()
    {
        Product excursion = await SeedProductAsync(ProductType.GroupExcursion, 40m);
        Product transfer = await SeedProductAsync(ProductType.IndividualTransfer, 100m);
        OrderResponse created = await CreateOrderAsync(excursion.Id);
        string accessToken = (await Client.RegisterAndLoginAsync(Email, Password)).AccessToken;

        HttpResponseMessage response = await Client.CreateOrderItemsAsync(
            created.Id,
            accessToken,
            OrdersApi.NewItem(transfer.Id),
            OrdersApi.NewItem(excursion.Id, passengers: 3));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        IReadOnlyList<OrderItemResponse> items = await response.ReadOrderItemsAsync();
        items.Select(item => item.ProductId).ShouldBe([transfer.Id, excursion.Id]);
        Order stored = await QueryDatabaseAsync(db => db.Orders
            .AsNoTracking()
            .Include(storedOrder => storedOrder.Items)
            .SingleAsync(storedOrder => storedOrder.Id == created.Id, CancellationToken));
        stored.Items.Count.ShouldBe(3);
        stored.TotalPrice.ShouldBe(300m);
    }

    [Fact]
    public async Task Item_for_unknown_order_is_not_found()
    {
        Product product = await SeedProductAsync(ProductType.GroupExcursion, 40m);
        string accessToken = (await Client.RegisterAndLoginAsync(Email, Password)).AccessToken;

        HttpResponseMessage response = await Client.CreateOrderItemsAsync(
            Guid.CreateVersion7(),
            accessToken,
            OrdersApi.NewItem(product.Id));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Item_cannot_be_added_without_sign_in_and_saves_nothing()
    {
        Product product = await SeedProductAsync(ProductType.GroupExcursion, 40m);
        OrderResponse created = await CreateOrderAsync(product.Id);

        HttpResponseMessage response = await Client.CreateOrderItemsAsync(
            created.Id,
            accessToken: null,
            OrdersApi.NewItem(product.Id));

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await QueryDatabaseAsync(db => db.Set<OrderItem>().CountAsync(CancellationToken))).ShouldBe(1);
    }

    private async Task<OrderResponse> CreateOrderAsync(Guid productId)
    {
        string accessToken = (await Client.RegisterAndLoginAsync(Email, Password)).AccessToken;
        HttpResponseMessage response = await Client.CreateOrderForNewCustomerAsync(
            accessToken,
            OrdersApi.NewItem(productId));
        response.EnsureSuccessStatusCode();
        return await response.ReadCreatedOrderAsync();
    }

    private async Task<Product> SeedProductAsync(ProductType type, decimal price)
    {
        var product = new Product
        {
            Id = Guid.CreateVersion7(),
            Type = type,
            Name = $"{type} product",
            SeoDescription = "Seeded for an order test",
            Prices = BasePrices(price),
        };
        await QueryDatabaseAsync(db =>
        {
            db.Products.Add(product);
            return db.SaveChangesAsync(CancellationToken);
        });
        return product;
    }
}
