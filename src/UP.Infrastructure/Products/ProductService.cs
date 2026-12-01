using System.Linq.Expressions;

using Microsoft.EntityFrameworkCore;

using UP.Application.Images;
using UP.Application.Products;
using UP.Domain.Currencies;
using UP.Domain.Images;
using UP.Domain.Languages;
using UP.Domain.Products;
using UP.Infrastructure.Persistence;

namespace UP.Infrastructure.Products;

internal sealed class ProductService(AppDbContext dbContext, IImageService imageService) : IProductService
{
    private const string LikeEscape = @"\";

    private static readonly Expression<Func<Product, decimal>> BasePrice = product => product.Prices
        .Where(price => price.Currency!.IsBase)
        .Select(price => price.Amount)
        .FirstOrDefault();

    public async Task<CreateProductsResult> CreateAsync(
        IReadOnlyList<Product> products,
        CancellationToken cancellationToken)
    {
        (Dictionary<Guid, Currency> currencies, ProductPricesError? pricesError) =
            await LoadPriceCurrenciesAsync(products, cancellationToken);

        if (pricesError is not null)
        {
            return new CreateProductsResult([], pricesError, null);
        }

        (Dictionary<Guid, Language> languages, ProductTranslationsError? translationsError) =
            await LoadTranslationLanguagesAsync(products, cancellationToken);

        if (translationsError is not null)
        {
            return new CreateProductsResult([], null, translationsError);
        }

        foreach (Product product in products)
        {
            product.Id = Guid.CreateVersion7();
            foreach (ProductPrice price in product.Prices)
            {
                price.ProductId = product.Id;
                price.Currency = currencies[price.CurrencyId];
            }

            foreach (ProductTranslation translation in product.Translations)
            {
                translation.ProductId = product.Id;
                translation.Language = languages[translation.LanguageId];
            }
        }

        dbContext.Products.AddRange(products);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new CreateProductsResult(products, null, null);
    }

    public async Task<ProductsPage> GetAllAsync(ProductsQuery query, CancellationToken cancellationToken)
    {
        IQueryable<Product> matching = dbContext.Products.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.GlobalFilter))
        {
            string pattern = $"%{EscapeLikePattern(query.GlobalFilter.Trim())}%";
            matching = matching.Where(product =>
                EF.Functions.ILike(product.Name, pattern, LikeEscape)
                || EF.Functions.ILike(product.SeoDescription, pattern, LikeEscape)
                || EF.Functions.ILike(product.ShortDescription, pattern, LikeEscape)
                || product.Translations.Any(translation =>
                    EF.Functions.ILike(translation.Name, pattern, LikeEscape)
                    || EF.Functions.ILike(translation.SeoDescription, pattern, LikeEscape)
                    || EF.Functions.ILike(translation.ShortDescription, pattern, LikeEscape)));
        }

        int totalRecords = await matching.CountAsync(cancellationToken);
        List<Product> items = await Sort(matching, query.SortField, query.SortOrder)
            .Skip(query.First)
            .Take(query.Rows)
            .Include(product => product.Prices)
            .ThenInclude(price => price.Currency)
            .ToListAsync(cancellationToken);

        await AddCalculatedPricesAsync(items, cancellationToken);

        return new ProductsPage(items, totalRecords);
    }

    public async Task<IReadOnlyList<ProductDetails>> GetByIdsAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken)
    {
        List<Product> products = await dbContext.Products
            .AsNoTracking()
            .Include(product => product.Prices)
            .ThenInclude(price => price.Currency)
            .Include(product => product.Translations)
            .ThenInclude(translation => translation.Language)
            .Where(product => ids.Contains(product.Id))
            .ToListAsync(cancellationToken);

        await AddCalculatedPricesAsync(products, cancellationToken);

        IReadOnlyList<PublicImage> images = await imageService.GetAllAsync(
            ImageEntityType.Product,
            ids,
            cancellationToken);

        return
        [
            .. ids
                .Select(id => products.Find(product => product.Id == id))
                .OfType<Product>()
                .Select(product => new ProductDetails(
                    product,
                    [.. images.Where(image => image.EntityId == product.Id)])),
        ];
    }

    public async Task<UpdateProductsResult> UpdateAsync(
        IReadOnlyList<Product> products,
        CancellationToken cancellationToken)
    {
        List<Guid> ids = [.. products.Select(product => product.Id)];
        List<Product> existingProducts = await dbContext.Products
            .Include(product => product.Prices)
            .ThenInclude(price => price.Currency)
            .Include(product => product.Translations)
            .Where(product => ids.Contains(product.Id))
            .ToListAsync(cancellationToken);
        List<Guid> missingIds = [.. ids.Except(existingProducts.Select(product => product.Id))];

        if (missingIds.Count > 0)
        {
            return new UpdateProductsResult([], missingIds, null, null);
        }

        (Dictionary<Guid, Currency> currencies, ProductPricesError? pricesError) =
            await LoadPriceCurrenciesAsync(products, cancellationToken);

        if (pricesError is not null)
        {
            return new UpdateProductsResult([], [], pricesError, null);
        }

        (Dictionary<Guid, Language> languages, ProductTranslationsError? translationsError) =
            await LoadTranslationLanguagesAsync(products, cancellationToken);

        if (translationsError is not null)
        {
            return new UpdateProductsResult([], [], null, translationsError);
        }

        foreach (Product existingProduct in existingProducts)
        {
            Product product = products.First(product => product.Id == existingProduct.Id);
            dbContext.Entry(existingProduct).CurrentValues.SetValues(product);
            existingProduct.Route = product.Route;
            ReplacePrices(existingProduct, product.Prices, currencies);
            ReplaceTranslations(existingProduct, product.Translations, languages);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return new UpdateProductsResult(
            [.. ids.Select(id => existingProducts.First(product => product.Id == id))],
            [],
            null,
            null);
    }

    public async Task<DeleteProductsResult> DeleteAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken)
    {
        List<Product> existingProducts = await dbContext.Products
            .Where(product => ids.Contains(product.Id))
            .ToListAsync(cancellationToken);
        List<Guid> missingIds = [.. ids.Except(existingProducts.Select(product => product.Id))];

        if (missingIds.Count > 0)
        {
            return new DeleteProductsResult(missingIds, []);
        }

        List<Guid> idsInOrders = await dbContext.Orders
            .SelectMany(order => order.Items)
            .Where(item => ids.Contains(item.ProductId))
            .Select(item => item.ProductId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (idsInOrders.Count > 0)
        {
            return new DeleteProductsResult([], idsInOrders);
        }

        dbContext.Products.RemoveRange(existingProducts);
        await dbContext.SaveChangesAsync(cancellationToken);

        await imageService.DeleteAllAsync(ImageEntityType.Product, ids, cancellationToken);

        return new DeleteProductsResult([], []);
    }

    private async Task AddCalculatedPricesAsync(List<Product> products, CancellationToken cancellationToken)
    {
        List<Currency> currencies = await dbContext.Currencies.AsNoTracking().ToListAsync(cancellationToken);

        foreach (Product product in products)
        {
            product.AddCalculatedPrices(currencies);
        }
    }

    private async Task<(Dictionary<Guid, Currency> Currencies, ProductPricesError? Error)> LoadPriceCurrenciesAsync(
        IReadOnlyList<Product> products,
        CancellationToken cancellationToken)
    {
        List<Guid> currencyIds =
            [.. products.SelectMany(product => product.Prices).Select(price => price.CurrencyId).Distinct()];
        Dictionary<Guid, Currency> currencies = await dbContext.Currencies
            .Where(currency => currencyIds.Contains(currency.Id) || currency.IsBase)
            .ToDictionaryAsync(currency => currency.Id, cancellationToken);

        List<Guid> missingCurrencyIds = [.. currencyIds.Where(id => !currencies.ContainsKey(id))];
        if (missingCurrencyIds.Count > 0)
        {
            return (currencies, new ProductPricesError(missingCurrencyIds, null));
        }

        Currency? baseCurrency = currencies.Values.FirstOrDefault(currency => currency.IsBase);
        bool missingBasePrice = baseCurrency is null
            || products.Any(product => !product.Prices.Exists(price => price.CurrencyId == baseCurrency.Id));

        return missingBasePrice
            ? (currencies, new ProductPricesError([], baseCurrency?.Code))
            : (currencies, null);
    }

    private async Task<(Dictionary<Guid, Language> Languages, ProductTranslationsError? Error)>
        LoadTranslationLanguagesAsync(IReadOnlyList<Product> products, CancellationToken cancellationToken)
    {
        List<Guid> languageIds =
            [.. products.SelectMany(product => product.Translations).Select(translation => translation.LanguageId).Distinct()];
        Dictionary<Guid, Language> languages = await dbContext.Languages
            .Where(language => languageIds.Contains(language.Id))
            .ToDictionaryAsync(language => language.Id, cancellationToken);

        List<Guid> missingLanguageIds = [.. languageIds.Where(id => !languages.ContainsKey(id))];
        if (missingLanguageIds.Count > 0)
        {
            return (languages, new ProductTranslationsError(missingLanguageIds, null));
        }

        Language? defaultLanguage = languages.Values.FirstOrDefault(language => language.IsDefault);

        return defaultLanguage is null
            ? (languages, null)
            : (languages, new ProductTranslationsError([], defaultLanguage.Code));
    }

    private static void ReplaceTranslations(
        Product existingProduct,
        List<ProductTranslation> translations,
        Dictionary<Guid, Language> languages)
    {
        existingProduct.Translations.RemoveAll(existing =>
            !translations.Exists(translation => translation.LanguageId == existing.LanguageId));

        foreach (ProductTranslation translation in translations)
        {
            ProductTranslation? existing =
                existingProduct.Translations.Find(each => each.LanguageId == translation.LanguageId);
            if (existing is not null)
            {
                existing.Name = translation.Name;
                existing.ShortDescription = translation.ShortDescription;
                existing.SeoDescription = translation.SeoDescription;
                existing.Route = translation.Route;
                continue;
            }

            existingProduct.Translations.Add(new ProductTranslation
            {
                ProductId = existingProduct.Id,
                LanguageId = translation.LanguageId,
                Language = languages[translation.LanguageId],
                Name = translation.Name,
                ShortDescription = translation.ShortDescription,
                SeoDescription = translation.SeoDescription,
                Route = translation.Route,
            });
        }
    }

    private static void ReplacePrices(
        Product existingProduct,
        List<ProductPrice> prices,
        Dictionary<Guid, Currency> currencies)
    {
        existingProduct.Prices.RemoveAll(existing =>
            !prices.Exists(price => price.CurrencyId == existing.CurrencyId));

        foreach (ProductPrice price in prices)
        {
            ProductPrice? existing = existingProduct.Prices.Find(each => each.CurrencyId == price.CurrencyId);
            if (existing is not null)
            {
                existing.Amount = price.Amount;
                continue;
            }

            existingProduct.Prices.Add(new ProductPrice
            {
                ProductId = existingProduct.Id,
                CurrencyId = price.CurrencyId,
                Currency = currencies[price.CurrencyId],
                Amount = price.Amount,
            });
        }
    }

    private static IQueryable<Product> Sort(
        IQueryable<Product> products,
        ProductSortField? sortField,
        int sortOrder)
    {
        bool descending = sortOrder < 0;

        IOrderedQueryable<Product> sorted = sortField switch
        {
            ProductSortField.Name => descending
                ? products.OrderByDescending(product => product.Name)
                : products.OrderBy(product => product.Name),
            ProductSortField.Type => descending
                ? products.OrderByDescending(product => product.Type)
                : products.OrderBy(product => product.Type),
            ProductSortField.Price => descending
                ? products.OrderByDescending(BasePrice)
                : products.OrderBy(BasePrice),
            _ => descending
                ? products.OrderByDescending(product => product.Id)
                : products.OrderBy(product => product.Id),
        };

        return sorted.ThenBy(product => product.Id);
    }

    private static string EscapeLikePattern(string text) =>
        text.Replace(LikeEscape, LikeEscape + LikeEscape, StringComparison.Ordinal)
            .Replace("%", LikeEscape + "%", StringComparison.Ordinal)
            .Replace("_", LikeEscape + "_", StringComparison.Ordinal);
}
