using System.Net;

using Amazon.S3;
using Amazon.S3.Model;

using Microsoft.Extensions.DependencyInjection;

using UP.Domain.Currencies;
using UP.Domain.Languages;
using UP.Domain.Products;
using UP.Infrastructure.Persistence;

namespace UP.Api.IntegrationTests.TestHost;

[Collection(ApiCollectionDefinition.Name)]
public abstract class IntegrationTest(ApiFactory factory) : IAsyncLifetime
{
    private readonly List<HttpClient> _clients = [];

    protected ApiFactory Factory { get; } = factory;

    protected HttpClient Client { get; } = factory.CreateHttpsClient();

    protected static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public static readonly Guid BaseCurrencyId = Guid.Parse("01938000-0000-7000-8000-000000000001");

    public const string DefaultLanguageCode = "en";

    public async ValueTask InitializeAsync()
    {
        await Factory.ResetDatabaseAsync();
        await QueryDatabaseAsync(db =>
        {
            db.Currencies.Add(new Currency
            {
                Id = BaseCurrencyId,
                Code = "EUR",
                Name = "Euro",
                Symbol = "€",
                IsBase = true,
                CreatedAt = DateTimeOffset.UtcNow,
            });
            db.Languages.Add(new Language
            {
                Id = Guid.CreateVersion7(),
                Code = DefaultLanguageCode,
                Name = "English",
                NativeName = "English",
                IsDefault = true,
                CreatedAt = DateTimeOffset.UtcNow,
            });
            return db.SaveChangesAsync(CancellationToken);
        });
    }

    public static Dictionary<string, string> InDefaultLanguage(string text) => new() { [DefaultLanguageCode] = text };

    protected static List<ProductPrice> BasePrices(decimal amount) =>
        [new() { CurrencyId = BaseCurrencyId, Amount = amount }];

    protected static Product SeededProduct(ProductType type, string name, string seoDescription, decimal price)
    {
        Product product = type switch
        {
            ProductType.GroupExcursion => new GroupExcursion(),
            ProductType.IndividualExcursion => new IndividualExcursion(),
            ProductType.GroupTransfer => new GroupTransfer(),
            ProductType.IndividualTransfer => new IndividualTransfer
            {
                From = InDefaultLanguage("Prague Airport"),
                To = InDefaultLanguage("Karlovy Vary"),
            },
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
        };
        product.Id = Guid.CreateVersion7();
        product.Name = InDefaultLanguage(name);
        product.SeoDescription = InDefaultLanguage(seoDescription);
        product.Prices = BasePrices(price);
        return product;
    }

    public ValueTask DisposeAsync()
    {
        Client.Dispose();
        _clients.ForEach(client => client.Dispose());
        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }

    protected HttpClient CreateSessionClient() => Track(Factory.CreateHttpsClient());

    protected HttpClient CreateClientWithoutCookies() => Track(Factory.CreateHttpsClient(handleCookies: false));

    protected async Task<T> QueryDatabaseAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        await using AsyncServiceScope scope = Factory.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    protected async Task<StoredFile?> ReadStoredFileAsync(string key)
    {
        try
        {
            using GetObjectResponse stored = await Factory.Services.GetRequiredService<IAmazonS3>()
                .GetObjectAsync(ApiFactory.ImagesBucket, key, CancellationToken);
            using var content = new MemoryStream();
            await stored.ResponseStream.CopyToAsync(content, CancellationToken);
            return new StoredFile(content.ToArray(), stored.Headers.ContentType);
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    protected async Task<int> CountStoredFilesAsync(string keyPrefix)
    {
        ListObjectsV2Response listing = await Factory.Services.GetRequiredService<IAmazonS3>().ListObjectsV2Async(
            new ListObjectsV2Request { BucketName = ApiFactory.ImagesBucket, Prefix = keyPrefix },
            CancellationToken);
        return listing.S3Objects?.Count ?? 0;
    }

    private HttpClient Track(HttpClient client)
    {
        _clients.Add(client);
        return client;
    }
}
