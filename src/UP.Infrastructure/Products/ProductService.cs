using System.Linq.Expressions;

using Microsoft.EntityFrameworkCore;

using UP.Application.Images;
using UP.Application.MeetingPoints;
using UP.Application.Products;
using UP.Application.Vehicles;
using UP.Domain.ContentLanguages;
using UP.Domain.Currencies;
using UP.Domain.Images;
using UP.Domain.MeetingPoints;
using UP.Domain.Products;
using UP.Domain.Schedules;
using UP.Domain.Vehicles;
using UP.Infrastructure.Ordering;
using UP.Infrastructure.Persistence;
using UP.Infrastructure.Translations;

namespace UP.Infrastructure.Products;

internal sealed class ProductService(
    AppDbContext dbContext,
    IImageService imageService,
    TimeProvider timeProvider) : IProductService
{
    private const string LikeEscape = @"\";
    private const string CopyNamePrefix = "(copy) ";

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
            return new CreateProductsResult([], pricesError, null, [], []);
        }

        ProductTranslationsError? translationsError = await CheckTranslationsAsync(products, cancellationToken);

        if (translationsError is not null)
        {
            return new CreateProductsResult([], null, translationsError, [], []);
        }

        List<Guid> missingMeetingPointIds = await FindMissingMeetingPointIdsAsync(products, cancellationToken);

        if (missingMeetingPointIds.Count > 0)
        {
            return new CreateProductsResult([], null, null, missingMeetingPointIds, []);
        }

        List<Guid> missingVehicleIds = await FindMissingVehicleIdsAsync(products, cancellationToken);

        if (missingVehicleIds.Count > 0)
        {
            return new CreateProductsResult([], null, null, [], missingVehicleIds);
        }

        int sortOrder = await SortOrdering.NextSortOrderAsync(dbContext.Products, cancellationToken);
        foreach (Product product in products)
        {
            product.Id = Guid.CreateVersion7();
            product.SortOrder = sortOrder++;
            foreach (ProductPrice price in product.Prices)
            {
                price.ProductId = product.Id;
                price.Currency = currencies[price.CurrencyId];
            }

            foreach (ProductMeetingPoint link in product.MeetingPoints)
            {
                link.ProductId = product.Id;
            }

            foreach (ProductVehicle link in product.Vehicles)
            {
                link.ProductId = product.Id;
            }
        }

        dbContext.Products.AddRange(products);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new CreateProductsResult(products, null, null, [], []);
    }

    public async Task<ProductsPage> GetAllAsync(ProductsQuery query, CancellationToken cancellationToken)
    {
        IQueryable<Product> matching = dbContext.Products.AsNoTracking();

        if (query.PublishedOnly)
        {
            matching = matching.Where(product => product.Status == ProductStatus.Published);
        }

        if (query.Type is ProductType type)
        {
            matching = matching.Where(product => product.Type == type);
        }

        if (!string.IsNullOrWhiteSpace(query.GlobalFilter))
        {
            string pattern = $"%{EscapeLikePattern(query.GlobalFilter.Trim())}%";
            matching = matching.Where(product =>
                EF.Functions.ILike(TranslatedTextFunctions.AllLanguages(product.Name), pattern, LikeEscape)
                || EF.Functions.ILike(TranslatedTextFunctions.AllLanguages(product.SeoDescription), pattern, LikeEscape)
                || EF.Functions.ILike(TranslatedTextFunctions.AllLanguages(product.ShortDescription), pattern, LikeEscape));
        }

        string defaultLanguageCode = await DefaultLanguageCodeAsync(cancellationToken);

        int totalRecords = await matching.CountAsync(cancellationToken);
        List<Product> items = await Sort(matching, query.SortField, query.SortOrder, defaultLanguageCode)
            .Skip(query.First)
            .Take(query.Rows)
            .Include(product => product.Prices)
            .ThenInclude(price => price.Currency)
            .ToListAsync(cancellationToken);

        await AddCalculatedPricesAsync(items, cancellationToken);

        IReadOnlyDictionary<Guid, string> thumbnailUrls = await imageService.GetCoverThumbnailUrlsAsync(
            ImageEntityType.Product,
            [.. items.Select(product => product.Id)],
            cancellationToken);

        return new ProductsPage(items, totalRecords, defaultLanguageCode, thumbnailUrls);
    }

    public Task<bool> MoveAsync(Guid id, Guid targetId, CancellationToken cancellationToken) =>
        SortOrdering.MoveAsync(dbContext, dbContext.Products, id, targetId, cancellationToken);

    public async Task<IReadOnlyList<ProductDetails>> GetByIdsAsync(
        IReadOnlyList<Guid> ids,
        bool publishedOnly,
        CancellationToken cancellationToken)
    {
        List<Product> products = await dbContext.Products
            .AsNoTracking()
            .Include(product => product.Prices)
            .ThenInclude(price => price.Currency)
            .Include(product => product.MeetingPoints)
            .ThenInclude(link => link.MeetingPoint)
            .Include(product => product.Vehicles)
            .ThenInclude(link => link.Vehicle)
            .Where(product => ids.Contains(product.Id))
            .Where(product => !publishedOnly || product.Status == ProductStatus.Published)
            .ToListAsync(cancellationToken);

        await AddCalculatedPricesAsync(products, cancellationToken);

        IReadOnlyList<PublicImage> images = await imageService.GetAllAsync(
            ImageEntityType.Product,
            ids,
            cancellationToken);

        List<Guid> meetingPointIds =
            [.. products.SelectMany(product => product.MeetingPoints).Select(link => link.MeetingPointId).Distinct()];
        IReadOnlyList<PublicImage> meetingPointImages = meetingPointIds.Count > 0
            ? await imageService.GetAllAsync(ImageEntityType.MeetingPoint, meetingPointIds, cancellationToken)
            : [];

        List<Guid> vehicleIds =
            [.. products.SelectMany(product => product.Vehicles).Select(link => link.VehicleId).Distinct()];
        IReadOnlyList<PublicImage> vehicleImages = vehicleIds.Count > 0
            ? await imageService.GetAllAsync(ImageEntityType.Vehicle, vehicleIds, cancellationToken)
            : [];

        return
        [
            .. ids
                .Select(id => products.Find(product => product.Id == id))
                .OfType<Product>()
                .Select(product => new ProductDetails(
                    product,
                    [.. images.Where(image => image.EntityId == product.Id)],
                    ToMeetingPointDetails(product, meetingPointImages),
                    ToVehicleDetails(product, vehicleImages))),
        ];
    }

    public async Task<PublishedProduct?> GetPublishedAsync(Guid id, CancellationToken cancellationToken)
    {
        IReadOnlyList<ProductDetails> products = await GetByIdsAsync([id], publishedOnly: true, cancellationToken);

        if (products.Count == 0)
        {
            return null;
        }

        List<PlanStep> planSteps = await dbContext.Products
            .AsNoTracking()
            .Where(product => product.Id == id)
            .SelectMany(product => product.PlanSteps)
            .OrderBy(step => step.SortOrder)
            .ThenBy(step => step.Id)
            .ToListAsync(cancellationToken);

        Schedule? schedule = await dbContext.Schedules
            .AsNoTracking()
            .SingleOrDefaultAsync(schedule => schedule.ProductId == id, cancellationToken);
        DateOnly today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

        return new PublishedProduct(
            products[0],
            planSteps,
            schedule is null ? [] : ProductDepartures.Upcoming(schedule, today));
    }

    public async Task<UpdateProductsResult> UpdateAsync(
        IReadOnlyList<Product> products,
        CancellationToken cancellationToken)
    {
        List<Guid> ids = [.. products.Select(product => product.Id)];
        List<Product> existingProducts = await dbContext.Products
            .Include(product => product.Prices)
            .ThenInclude(price => price.Currency)
            .Include(product => product.MeetingPoints)
            .Include(product => product.Vehicles)
            .Where(product => ids.Contains(product.Id))
            .ToListAsync(cancellationToken);
        List<Guid> missingIds = [.. ids.Except(existingProducts.Select(product => product.Id))];

        if (missingIds.Count > 0)
        {
            return new UpdateProductsResult([], missingIds, [], null, null, [], []);
        }

        List<Guid> typeChangedIds =
        [
            .. existingProducts
                .Where(existing => products.First(product => product.Id == existing.Id).Type != existing.Type)
                .Select(existing => existing.Id),
        ];

        if (typeChangedIds.Count > 0)
        {
            return new UpdateProductsResult([], [], typeChangedIds, null, null, [], []);
        }

        (Dictionary<Guid, Currency> currencies, ProductPricesError? pricesError) =
            await LoadPriceCurrenciesAsync(products, cancellationToken);

        if (pricesError is not null)
        {
            return new UpdateProductsResult([], [], [], pricesError, null, [], []);
        }

        ProductTranslationsError? translationsError = await CheckTranslationsAsync(products, cancellationToken);

        if (translationsError is not null)
        {
            return new UpdateProductsResult([], [], [], null, translationsError, [], []);
        }

        List<Guid> missingMeetingPointIds = await FindMissingMeetingPointIdsAsync(products, cancellationToken);

        if (missingMeetingPointIds.Count > 0)
        {
            return new UpdateProductsResult([], [], [], null, null, missingMeetingPointIds, []);
        }

        List<Guid> missingVehicleIds = await FindMissingVehicleIdsAsync(products, cancellationToken);

        if (missingVehicleIds.Count > 0)
        {
            return new UpdateProductsResult([], [], [], null, null, [], missingVehicleIds);
        }

        foreach (Product existingProduct in existingProducts)
        {
            Product product = products.First(product => product.Id == existingProduct.Id);
            product.SortOrder = existingProduct.SortOrder;
            product.Status = existingProduct.Status;
            dbContext.Entry(existingProduct).CurrentValues.SetValues(product);
            ReplacePrices(existingProduct, product.Prices, currencies);
            ReplaceMeetingPoints(existingProduct, product.MeetingPoints);
            ReplaceVehicles(existingProduct, product.Vehicles);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return new UpdateProductsResult(
            [.. ids.Select(id => existingProducts.First(product => product.Id == id))],
            [],
            [],
            null,
            null,
            [],
            []);
    }

    public async Task<bool> UpdateStatusAsync(Guid id, ProductStatus status, CancellationToken cancellationToken)
    {
        Product? product = await dbContext.Products.FindAsync([id], cancellationToken);

        if (product is null)
        {
            return false;
        }

        product.Status = status;
        await dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<CopyProductsResult> CopyAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken)
    {
        List<Product> sources = await dbContext.Products
            .AsNoTracking()
            .Include(product => product.Prices)
            .Include(product => product.MeetingPoints)
            .Include(product => product.Vehicles)
            .Include(product => product.PlanSteps)
            .Include(product => product.Schedule)
            .Where(product => ids.Contains(product.Id))
            .ToListAsync(cancellationToken);
        List<Guid> missingIds = [.. ids.Except(sources.Select(product => product.Id))];

        if (missingIds.Count > 0)
        {
            return new CopyProductsResult([], missingIds);
        }

        List<Product> copies = [.. ids.Select(id => sources.First(product => product.Id == id))];
        int sortOrder = await SortOrdering.NextSortOrderAsync(dbContext.Products, cancellationToken);
        foreach (Product copy in copies)
        {
            copy.Id = Guid.CreateVersion7();
            copy.SortOrder = sortOrder++;
            copy.Status = ProductStatus.Draft;
            copy.Name = copy.Name.ToDictionary(text => text.Key, text => text.Value.StartsWith(CopyNamePrefix, StringComparison.Ordinal) ? text.Value : CopyNamePrefix + text.Value);
            copy.Prices.ForEach(price => price.ProductId = copy.Id);
            copy.MeetingPoints.ForEach(link => link.ProductId = copy.Id);
            copy.Vehicles.ForEach(link => link.ProductId = copy.Id);
            copy.PlanSteps.ForEach(step =>
            {
                step.Id = Guid.CreateVersion7();
                step.ProductId = copy.Id;
            });

            if (copy.Schedule is not null)
            {
                copy.Schedule.Id = Guid.CreateVersion7();
                copy.Schedule.ProductId = copy.Id;
            }
        }

        dbContext.Products.AddRange(copies);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new CopyProductsResult(copies, []);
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

    private async Task<string> DefaultLanguageCodeAsync(CancellationToken cancellationToken) =>
        await dbContext.ContentLanguages
            .Where(language => language.IsDefault)
            .Select(language => language.Code)
            .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;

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

    private async Task<ProductTranslationsError?> CheckTranslationsAsync(
        IReadOnlyList<Product> products,
        CancellationToken cancellationToken)
    {
        List<ContentLanguage> languages = await dbContext.ContentLanguages.AsNoTracking().ToListAsync(cancellationToken);
        ContentLanguage? defaultLanguage = languages.Find(language => language.IsDefault);
        HashSet<string> languageCodes = [.. languages.Select(language => language.Code)];

        List<string> unknownLanguageCodes =
        [
            .. products
                .SelectMany(product => product.Texts())
                .SelectMany(text => text.Keys)
                .Distinct()
                .Where(languageCode => !languageCodes.Contains(languageCode))
                .Order(StringComparer.Ordinal),
        ];

        if (unknownLanguageCodes.Count > 0 || defaultLanguage is null)
        {
            return new ProductTranslationsError(unknownLanguageCodes, defaultLanguage?.Code, []);
        }

        List<string> incompleteLanguageCodes =
        [
            .. languages
                .Where(language => products.Any(product => !HasRequiredTexts(product, language)))
                .OrderByDescending(language => language.IsDefault)
                .ThenBy(language => language.Code, StringComparer.Ordinal)
                .Select(language => language.Code),
        ];

        return incompleteLanguageCodes.Count > 0
            ? new ProductTranslationsError([], defaultLanguage.Code, incompleteLanguageCodes)
            : null;
    }

    private async Task<List<Guid>> FindMissingMeetingPointIdsAsync(
        IReadOnlyList<Product> products,
        CancellationToken cancellationToken)
    {
        List<Guid> meetingPointIds =
            [.. products.SelectMany(product => product.MeetingPoints).Select(link => link.MeetingPointId).Distinct()];
        List<Guid> existingIds = await dbContext.MeetingPoints
            .Where(meetingPoint => meetingPointIds.Contains(meetingPoint.Id))
            .Select(meetingPoint => meetingPoint.Id)
            .ToListAsync(cancellationToken);

        return [.. meetingPointIds.Except(existingIds)];
    }

    private static List<MeetingPointDetails> ToMeetingPointDetails(
        Product product,
        IReadOnlyList<PublicImage> meetingPointImages) =>
    [
        .. product.MeetingPoints
            .OrderBy(link => link.SortOrder)
            .Select(link => link.MeetingPoint)
            .OfType<MeetingPoint>()
            .Select(meetingPoint => new MeetingPointDetails(
                meetingPoint,
                [.. meetingPointImages.Where(image => image.EntityId == meetingPoint.Id)])),
    ];

    private static void ReplaceMeetingPoints(Product existingProduct, List<ProductMeetingPoint> links)
    {
        existingProduct.MeetingPoints.RemoveAll(existing =>
            !links.Exists(link => link.MeetingPointId == existing.MeetingPointId));

        foreach (ProductMeetingPoint link in links)
        {
            ProductMeetingPoint? existing =
                existingProduct.MeetingPoints.Find(each => each.MeetingPointId == link.MeetingPointId);
            if (existing is not null)
            {
                existing.SortOrder = link.SortOrder;
                continue;
            }

            existingProduct.MeetingPoints.Add(new ProductMeetingPoint
            {
                ProductId = existingProduct.Id,
                MeetingPointId = link.MeetingPointId,
                SortOrder = link.SortOrder,
            });
        }
    }

    private async Task<List<Guid>> FindMissingVehicleIdsAsync(
        IReadOnlyList<Product> products,
        CancellationToken cancellationToken)
    {
        List<Guid> vehicleIds =
            [.. products.SelectMany(product => product.Vehicles).Select(link => link.VehicleId).Distinct()];
        List<Guid> existingIds = await dbContext.Vehicles
            .Where(vehicle => vehicleIds.Contains(vehicle.Id))
            .Select(vehicle => vehicle.Id)
            .ToListAsync(cancellationToken);

        return [.. vehicleIds.Except(existingIds)];
    }

    private static List<VehicleDetails> ToVehicleDetails(
        Product product,
        IReadOnlyList<PublicImage> vehicleImages) =>
    [
        .. product.Vehicles
            .OrderBy(link => link.SortOrder)
            .Select(link => link.Vehicle)
            .OfType<Vehicle>()
            .Select(vehicle => new VehicleDetails(
                vehicle,
                [.. vehicleImages.Where(image => image.EntityId == vehicle.Id)])),
    ];

    private static void ReplaceVehicles(Product existingProduct, List<ProductVehicle> links)
    {
        existingProduct.Vehicles.RemoveAll(existing =>
            !links.Exists(link => link.VehicleId == existing.VehicleId));

        foreach (ProductVehicle link in links)
        {
            ProductVehicle? existing = existingProduct.Vehicles.Find(each => each.VehicleId == link.VehicleId);
            if (existing is not null)
            {
                existing.SortOrder = link.SortOrder;
                continue;
            }

            existingProduct.Vehicles.Add(new ProductVehicle
            {
                ProductId = existingProduct.Id,
                VehicleId = link.VehicleId,
                SortOrder = link.SortOrder,
            });
        }
    }

    private static bool HasRequiredTexts(Product product, ContentLanguage language)
    {
        bool used = language.IsDefault || product.Texts().Any(text => text.ContainsKey(language.Code));

        return !used || product.RequiredTexts().All(text => text.ContainsKey(language.Code));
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
        int sortOrder,
        string defaultLanguageCode)
    {
        bool descending = sortOrder < 0;

        IOrderedQueryable<Product> sorted = sortField switch
        {
            ProductSortField.Name => descending
                ? products.OrderByDescending(product => TranslatedTextFunctions.InLanguage(product.Name, defaultLanguageCode))
                : products.OrderBy(product => TranslatedTextFunctions.InLanguage(product.Name, defaultLanguageCode)),
            ProductSortField.Type => descending
                ? products.OrderByDescending(product => product.Type)
                : products.OrderBy(product => product.Type),
            ProductSortField.Price => descending
                ? products.OrderByDescending(BasePrice)
                : products.OrderBy(BasePrice),
            _ => descending
                ? products.OrderByDescending(product => product.SortOrder)
                : products.OrderBy(product => product.SortOrder),
        };

        return sorted.ThenBy(product => product.Id);
    }

    private static string EscapeLikePattern(string text) =>
        text.Replace(LikeEscape, LikeEscape + LikeEscape, StringComparison.Ordinal)
            .Replace("%", LikeEscape + "%", StringComparison.Ordinal)
            .Replace("_", LikeEscape + "_", StringComparison.Ordinal);
}
