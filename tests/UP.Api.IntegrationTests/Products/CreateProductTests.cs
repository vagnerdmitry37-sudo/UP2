using System.Net;

using Microsoft.EntityFrameworkCore;

using UP.Api.Auth;
using UP.Api.IntegrationTests.Auth;
using UP.Api.IntegrationTests.TestHost;
using UP.Api.Products;
using UP.Domain.Products;

namespace UP.Api.IntegrationTests.Products;

public sealed class CreateProductTests(ApiFactory factory) : IntegrationTest(factory)
{
    private const string Email = "seller@example.com";
    private const string Password = "correct-horse-battery";

    [Fact]
    public async Task Created_product_is_returned()
    {
        string accessToken = await SignInAsync();

        HttpResponseMessage response = await Client.CreateProductsAsync(accessToken, ProductsApi.NewProduct());

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        ProductDetailsResponse product = (await response.ReadProductsAsync()).ShouldHaveSingleItem();
        product.Id.ShouldNotBe(Guid.Empty);
        product.Type.ShouldBe(ProductType.GroupExcursion);
        product.Name[DefaultLanguageCode].ShouldBe("Old Town Walk");
        product.SeoDescription[DefaultLanguageCode].ShouldBe("Three hours through the historic centre");
        product.Prices.ShouldHaveSingleItem().Amount.ShouldBe(25.50m);
    }

    [Fact]
    public async Task Several_products_are_created_in_one_request()
    {
        string accessToken = await SignInAsync();

        HttpResponseMessage response = await Client.CreateProductsAsync(
            accessToken,
            ProductsApi.NewProduct(name: "Old Town Walk"),
            ProductsApi.NewProduct(type: "IndividualTransfer", name: "Airport to hotel", individualTransfer: ProductsApi.AirportTransfer));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        List<ProductDetailsResponse> products = await response.ReadProductsAsync();
        products.Select(product => product.Name[DefaultLanguageCode]).ShouldBe(["Old Town Walk", "Airport to hotel"]);
        products.Select(product => product.Id).Distinct().Count().ShouldBe(2);
        int savedCount = await QueryDatabaseAsync(db => db.Products.CountAsync(CancellationToken));
        savedCount.ShouldBe(2);
    }

    [Fact]
    public async Task Created_product_is_saved()
    {
        string accessToken = await SignInAsync();

        ProductDetailsResponse created = (await (await Client.CreateProductsAsync(accessToken, ProductsApi.NewProduct()))
            .ReadProductsAsync()).ShouldHaveSingleItem();

        bool saved = await QueryDatabaseAsync(db => db.Products.AnyAsync(product => product.Id == created.Id, CancellationToken));
        saved.ShouldBeTrue();
    }

    [Fact]
    public async Task Transfer_can_be_created()
    {
        string accessToken = await SignInAsync();

        HttpResponseMessage response = await Client.CreateProductsAsync(
            accessToken,
            ProductsApi.NewProduct(type: "IndividualTransfer", name: "Airport to hotel", individualTransfer: ProductsApi.AirportTransfer));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        ProductDetailsResponse transfer = (await response.ReadProductsAsync()).ShouldHaveSingleItem();
        transfer.Type.ShouldBe(ProductType.IndividualTransfer);
        transfer.IndividualTransfer.ShouldNotBeNull();
        transfer.IndividualTransfer.From[DefaultLanguageCode].ShouldBe("Prague Airport");
        transfer.IndividualTransfer.To[DefaultLanguageCode].ShouldBe("Karlovy Vary");
    }

    [Fact]
    public async Task Plan_keeps_only_headings_paragraphs_and_line_breaks()
    {
        string accessToken = await SignInAsync();
        string sentPlan = """
            <h1>Day plan</h1><h3 class="time">07:00</h3><p onclick="steal()">Pick-up at the <strong>hotel</strong><br></p>
            <img src="x" onerror="steal()"><script>steal()</script><a href="javascript:steal()">Castle</a>
            """;

        HttpResponseMessage response = await Client.CreateProductsAsync(
            accessToken,
            ProductsApi.NewProduct(plan: InDefaultLanguage(sentPlan)));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        ProductDetailsResponse product = (await response.ReadProductsAsync()).ShouldHaveSingleItem();
        product.Plan[DefaultLanguageCode].ShouldBe("Day plan<h3>07:00</h3><p>Pick-up at the hotel<br></p>\nCastle");
    }

    [Fact]
    public async Task Plan_without_text_is_not_saved()
    {
        string accessToken = await SignInAsync();

        HttpResponseMessage response = await Client.CreateProductsAsync(
            accessToken,
            ProductsApi.NewProduct(plan: InDefaultLanguage("<p><br></p>")));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await response.ReadProductsAsync()).ShouldHaveSingleItem().Plan.ShouldBeEmpty();
    }

    [Fact]
    public async Task One_invalid_product_rejects_the_whole_request_and_saves_nothing()
    {
        string accessToken = await SignInAsync();

        HttpResponseMessage response = await Client.CreateProductsAsync(
            accessToken,
            ProductsApi.NewProduct(name: "Old Town Walk"),
            ProductsApi.NewProduct(name: ""));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(CancellationToken)).ShouldContain("[1].Name");
        int savedCount = await QueryDatabaseAsync(db => db.Products.CountAsync(CancellationToken));
        savedCount.ShouldBe(0);
    }

    [Fact]
    public async Task Negative_price_is_rejected()
    {
        string accessToken = await SignInAsync();

        HttpResponseMessage response = await Client.CreateProductsAsync(accessToken, ProductsApi.NewProduct(price: -1m));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Empty_list_is_rejected()
    {
        string accessToken = await SignInAsync();

        HttpResponseMessage response = await Client.CreateProductsAsync(accessToken);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task More_than_one_hundred_products_are_rejected()
    {
        string accessToken = await SignInAsync();

        HttpResponseMessage response = await Client.CreateProductsAsync(
            accessToken,
            [.. Enumerable.Range(0, 101).Select(_ => ProductsApi.NewProduct())]);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Price_sent_as_string_is_rejected()
    {
        string accessToken = await SignInAsync();

        HttpResponseMessage response = await Client.CreateProductsAsync(
            accessToken,
            new
            {
                type = "GroupExcursion",
                name = InDefaultLanguage("Old Town Walk"),
                seoDescription = InDefaultLanguage("Three hours through the historic centre"),
                shortDescription = new Dictionary<string, string>(),
                plan = new Dictionary<string, string>(),
                prices = new[] { new { currencyId = BaseCurrencyId, amount = "25.50" } },
            });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Creating_products_without_sign_in_is_rejected()
    {
        HttpResponseMessage response = await Client.CreateProductsAsync(accessToken: null, ProductsApi.NewProduct());

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private async Task<string> SignInAsync()
    {
        AccessTokenResponse token = await Client.RegisterAndLoginAsync(Email, Password);
        return token.AccessToken;
    }
}
