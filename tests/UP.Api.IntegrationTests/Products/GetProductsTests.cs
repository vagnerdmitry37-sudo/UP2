using System.Net;

using UP.Api.IntegrationTests.TestHost;

namespace UP.Api.IntegrationTests.Products;

public sealed class GetProductsTests(ApiFactory factory) : IntegrationTest(factory)
{
    [Fact]
    public async Task Anonymous_visitors_see_only_published_products()
    {
        string accessToken = await SignInAsync();
        Guid published = await Client.CreateProductAsync(accessToken, ProductsApi.ValidProduct());
        await Client.CreateProductAsync(accessToken, ProductsApi.ValidProduct());
        await Client.PublishProductAsync(accessToken, published);

        HttpResponseMessage response = await CreateClientWithoutCookies().GetProductsAsync();

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.ReadPageProductIdsAsync()).ShouldBe([published]);
    }
}
