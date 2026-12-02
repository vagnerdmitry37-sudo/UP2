using System.Net;
using System.Text.Json.Nodes;

using Microsoft.EntityFrameworkCore;

using UP.Api.IntegrationTests.TestHost;

namespace UP.Api.IntegrationTests.Products;

public sealed class CreateProductTests(ApiFactory factory) : IntegrationTest(factory)
{
    [Fact]
    public async Task Created_product_is_saved()
    {
        string accessToken = await SignInAsync();

        HttpResponseMessage response = await Client.CreateProductsAsync(accessToken, ProductsApi.ValidProduct());

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        Guid id = (await response.ReadProductIdsAsync()).ShouldHaveSingleItem();
        bool saved = await QueryDatabaseAsync(db => db.Products.AnyAsync(product => product.Id == id, CancellationToken));
        saved.ShouldBeTrue();
    }

    [Fact]
    public async Task One_invalid_product_refuses_whole_request_and_saves_nothing()
    {
        string accessToken = await SignInAsync();
        JsonObject invalidProduct = ProductsApi.ValidProduct();
        invalidProduct["prices"]![0]!["amount"] = -1m;

        HttpResponseMessage response = await Client.CreateProductsAsync(
            accessToken,
            ProductsApi.ValidProduct(),
            invalidProduct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        int savedCount = await QueryDatabaseAsync(db => db.Products.CountAsync(CancellationToken));
        savedCount.ShouldBe(0);
    }

    [Fact]
    public async Task Changing_products_requires_sign_in()
    {
        Guid id = await Client.CreateProductAsync(await SignInAsync(), ProductsApi.ValidProduct());
        JsonObject changedProduct = ProductsApi.ValidProduct();
        changedProduct["id"] = id;

        HttpResponseMessage create = await Client.CreateProductsAsync(accessToken: null, ProductsApi.ValidProduct());
        HttpResponseMessage update = await Client.UpdateProductsAsync(accessToken: null, changedProduct);
        HttpResponseMessage delete = await Client.DeleteProductsAsync(accessToken: null, id);

        create.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        update.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        delete.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        int savedCount = await QueryDatabaseAsync(db => db.Products.CountAsync(CancellationToken));
        savedCount.ShouldBe(1);
    }
}
