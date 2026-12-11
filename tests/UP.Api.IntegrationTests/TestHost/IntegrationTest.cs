using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

using UP.Api.Auth;
using UP.Api.IntegrationTests.Auth;
using UP.Domain.ContentLanguages;
using UP.Domain.Currencies;
using UP.Domain.Orders;
using UP.Infrastructure.Identity;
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
            db.ContentLanguages.Add(new ContentLanguage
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

    public ValueTask DisposeAsync()
    {
        Client.Dispose();
        _clients.ForEach(client => client.Dispose());
        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }

    protected HttpClient CreateSessionClient() => Track(Factory.CreateHttpsClient());

    protected HttpClient CreateClientWithoutCookies() => Track(Factory.CreateHttpsClient(handleCookies: false));

    protected async Task<string> SignInAsync() =>
        (await CreateUserAndLoginAsync(Client, "seller@example.com", "correct-horse-battery")).AccessToken;

    protected async Task CreateUserAsync(string email, string password)
    {
        await using AsyncServiceScope scope = Factory.Services.CreateAsyncScope();
        UserManager<ApplicationUser> userManager =
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        IdentityResult result = await userManager.CreateAsync(
            new ApplicationUser
            {
                Id = Guid.CreateVersion7(),
                FirstName = "Jane",
                LastName = "Doe",
                UserName = email,
                Email = email,
            },
            password);
        result.Succeeded.ShouldBeTrue();
    }

    protected async Task<AccessTokenResponse> CreateUserAndLoginAsync(HttpClient client, string email, string password)
    {
        await CreateUserAsync(email, password);
        HttpResponseMessage response = await client.LoginAsync(email, password);
        response.EnsureSuccessStatusCode();
        return await response.ReadAccessTokenAsync();
    }

    protected Task<int> SeedOrderAsync(Guid productId) => QueryDatabaseAsync(db =>
    {
        Guid orderId = Guid.CreateVersion7();
        db.Orders.Add(new Order
        {
            Id = orderId,
            Number = "1",
            CreatedAt = DateTimeOffset.UtcNow,
            Items = [new OrderItem { Id = Guid.CreateVersion7(), OrderId = orderId, ProductId = productId }],
        });
        return db.SaveChangesAsync(CancellationToken);
    });

    protected async Task<T> QueryDatabaseAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        await using AsyncServiceScope scope = Factory.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    private HttpClient Track(HttpClient client)
    {
        _clients.Add(client);
        return client;
    }
}
