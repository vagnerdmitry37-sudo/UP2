using System.Net;
using System.Text.Json.Nodes;

using Microsoft.EntityFrameworkCore;

using UP.Api.IntegrationTests.TestHost;
using UP.Domain.Products;

namespace UP.Api.IntegrationTests.Products;

public sealed class UpdateProductTests(ApiFactory factory) : IntegrationTest(factory)
{
    [Fact]
    public async Task Product_type_cannot_change_after_save()
    {
        string accessToken = await SignInAsync();
        Guid id = await Client.CreateProductAsync(accessToken, ProductsApi.ValidProduct());
        JsonObject changedProduct = ProductsApi.ValidProduct();
        changedProduct["id"] = id;
        changedProduct["type"] = "IndividualExcursion";

        HttpResponseMessage response = await Client.UpdateProductsAsync(accessToken, changedProduct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(CancellationToken)).ShouldContain("\"Type\"");
        ProductType savedType = await QueryDatabaseAsync(db => db.Products
            .Where(product => product.Id == id)
            .Select(product => product.Type)
            .SingleAsync(CancellationToken));
        savedType.ShouldBe(ProductType.GroupExcursion);
    }
}
