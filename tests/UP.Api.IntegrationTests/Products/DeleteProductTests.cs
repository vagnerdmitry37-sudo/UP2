using System.Net;

using Microsoft.EntityFrameworkCore;

using UP.Api.IntegrationTests.TestHost;

namespace UP.Api.IntegrationTests.Products;

public sealed class DeleteProductTests(ApiFactory factory) : IntegrationTest(factory)
{
    [Fact]
    public async Task Deleted_product_is_removed()
    {
        string accessToken = await SignInAsync();
        Guid id = await Client.CreateProductAsync(accessToken, ProductsApi.ValidProduct());

        HttpResponseMessage response = await Client.DeleteProductsAsync(accessToken, id);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        bool exists = await QueryDatabaseAsync(db => db.Products.AnyAsync(product => product.Id == id, CancellationToken));
        exists.ShouldBeFalse();
    }

    [Fact]
    public async Task Product_used_in_an_order_is_not_deleted()
    {
        string accessToken = await SignInAsync();
        Guid id = await Client.CreateProductAsync(accessToken, ProductsApi.ValidProduct());
        await SeedOrderAsync(id);

        HttpResponseMessage response = await Client.DeleteProductsAsync(accessToken, id);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        bool exists = await QueryDatabaseAsync(db => db.Products.AnyAsync(product => product.Id == id, CancellationToken));
        exists.ShouldBeTrue();
    }
}
