using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

using UP.Application.Currencies;
using UP.Domain.Currencies;
using UP.Domain.Products;
using UP.Infrastructure.Ordering;
using UP.Infrastructure.Persistence;

namespace UP.Infrastructure.Currencies;

internal sealed class CurrencyService(AppDbContext dbContext, TimeProvider timeProvider) : ICurrencyService
{
    private const string LikeEscape = @"\";
    private const int RateDecimals = 6;

    public async Task<CreateCurrenciesResult> CreateAsync(
        IReadOnlyList<Currency> currencies,
        CancellationToken cancellationToken)
    {
        List<string> codes = [.. currencies.Select(currency => currency.Code)];
        List<string> takenCodes = await dbContext.Currencies
            .Where(currency => codes.Contains(currency.Code))
            .Select(currency => currency.Code)
            .ToListAsync(cancellationToken);

        if (takenCodes.Count > 0)
        {
            return new CreateCurrenciesResult([], takenCodes);
        }

        Currency? oldBase = await dbContext.Currencies.FirstOrDefaultAsync(currency => currency.IsBase, cancellationToken);
        Currency? newBase = oldBase is null ? currencies[0] : null;

        DateTimeOffset now = timeProvider.GetUtcNow();
        int sortOrder = await SortOrdering.NextSortOrderAsync(dbContext.Currencies, cancellationToken);
        foreach (Currency currency in currencies)
        {
            currency.Id = Guid.CreateVersion7();
            currency.SortOrder = sortOrder++;
            currency.CreatedAt = now;
            currency.IsBase = false;
        }

        dbContext.Currencies.AddRange(currencies);

        if (newBase is not null)
        {
            await MoveBaseAsync(oldBase, newBase, cancellationToken);
        }

        await SaveWithBaseAsync(newBase?.Id, cancellationToken);

        return new CreateCurrenciesResult(currencies, []);
    }

    public async Task<UpdateCurrenciesResult> UpdateAsync(
        IReadOnlyList<Currency> currencies,
        CancellationToken cancellationToken)
    {
        List<Guid> ids = [.. currencies.Select(currency => currency.Id)];
        List<Currency> existingCurrencies = await dbContext.Currencies
            .Where(currency => ids.Contains(currency.Id))
            .ToListAsync(cancellationToken);
        List<Guid> missingIds = [.. ids.Except(existingCurrencies.Select(currency => currency.Id))];

        if (missingIds.Count > 0)
        {
            return new UpdateCurrenciesResult([], missingIds, []);
        }

        List<string> codes = [.. currencies.Select(currency => currency.Code)];
        List<string> takenCodes = await dbContext.Currencies
            .Where(currency => codes.Contains(currency.Code) && !ids.Contains(currency.Id))
            .Select(currency => currency.Code)
            .ToListAsync(cancellationToken);

        if (takenCodes.Count > 0)
        {
            return new UpdateCurrenciesResult([], [], takenCodes);
        }

        foreach (Currency existingCurrency in existingCurrencies)
        {
            Currency currency = currencies.First(currency => currency.Id == existingCurrency.Id);
            existingCurrency.Code = currency.Code;
            existingCurrency.Name = currency.Name;
            existingCurrency.Symbol = currency.Symbol;
            if (!existingCurrency.IsBase)
            {
                existingCurrency.Rate = currency.Rate;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return new UpdateCurrenciesResult(
            [.. ids.Select(id => existingCurrencies.First(currency => currency.Id == id))],
            [],
            []);
    }

    public async Task<Currency?> UpdateBaseCurrencyAsync(Guid id, CancellationToken cancellationToken)
    {
        Currency? newBase = await dbContext.Currencies.FirstOrDefaultAsync(currency => currency.Id == id, cancellationToken);
        if (newBase is null || newBase.IsBase)
        {
            return newBase;
        }

        Currency? oldBase = await dbContext.Currencies.FirstOrDefaultAsync(currency => currency.IsBase, cancellationToken);
        await MoveBaseAsync(oldBase, newBase, cancellationToken);
        await SaveWithBaseAsync(newBase.Id, cancellationToken);

        return newBase;
    }

    public async Task<DeleteCurrenciesResult> DeleteAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken)
    {
        List<Currency> existingCurrencies = await dbContext.Currencies
            .Where(currency => ids.Contains(currency.Id))
            .ToListAsync(cancellationToken);
        List<Guid> missingIds = [.. ids.Except(existingCurrencies.Select(currency => currency.Id))];

        if (missingIds.Count > 0)
        {
            return new DeleteCurrenciesResult(missingIds, null, []);
        }

        Currency? baseCurrency = existingCurrencies.Find(currency => currency.IsBase);
        if (baseCurrency is not null)
        {
            return new DeleteCurrenciesResult([], baseCurrency.Code, []);
        }

        List<string> codesInPrices = await dbContext.Set<ProductPrice>()
            .Where(price => ids.Contains(price.CurrencyId))
            .Select(price => price.Currency!.Code)
            .Distinct()
            .OrderBy(code => code)
            .ToListAsync(cancellationToken);

        if (codesInPrices.Count > 0)
        {
            return new DeleteCurrenciesResult([], null, codesInPrices);
        }

        dbContext.Currencies.RemoveRange(existingCurrencies);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new DeleteCurrenciesResult([], null, []);
    }

    public async Task<CurrenciesPage> GetAllAsync(
        int first,
        int rows,
        string? globalFilter,
        CancellationToken cancellationToken)
    {
        IQueryable<Currency> matching = dbContext.Currencies.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(globalFilter))
        {
            string pattern = $"%{EscapeLikePattern(globalFilter.Trim())}%";
            matching = matching.Where(currency =>
                EF.Functions.ILike(currency.Code, pattern, LikeEscape)
                || EF.Functions.ILike(currency.Name, pattern, LikeEscape)
                || EF.Functions.ILike(currency.Symbol, pattern, LikeEscape));
        }

        int totalRecords = await matching.CountAsync(cancellationToken);
        List<Currency> items = await matching
            .OrderBy(currency => currency.SortOrder)
            .ThenBy(currency => currency.Id)
            .Skip(first)
            .Take(rows)
            .ToListAsync(cancellationToken);

        return new CurrenciesPage(items, totalRecords);
    }

    public Task<bool> MoveAsync(Guid id, Guid targetId, CancellationToken cancellationToken) =>
        SortOrdering.MoveAsync(dbContext, dbContext.Currencies, id, targetId, cancellationToken);

    public async Task<IReadOnlyList<Currency>> GetByIdsAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken)
    {
        List<Currency> currencies = await dbContext.Currencies
            .AsNoTracking()
            .Where(currency => ids.Contains(currency.Id))
            .ToListAsync(cancellationToken);

        return [.. ids.Select(id => currencies.Find(currency => currency.Id == id)).OfType<Currency>()];
    }

    private async Task MoveBaseAsync(Currency? oldBase, Currency newBase, CancellationToken cancellationToken)
    {
        if (oldBase is not null)
        {
            Guid oldBaseId = oldBase.Id;
            Guid newBaseId = newBase.Id;
            List<ProductPrice> basePricesToConvert = await dbContext.Set<ProductPrice>()
                .AsNoTracking()
                .Where(price => price.CurrencyId == oldBaseId
                    && !dbContext.Set<ProductPrice>().Any(other =>
                        other.ProductId == price.ProductId && other.CurrencyId == newBaseId))
                .ToListAsync(cancellationToken);

            dbContext.Set<ProductPrice>().AddRange(basePricesToConvert.Select(price => new ProductPrice
            {
                ProductId = price.ProductId,
                CurrencyId = newBaseId,
                Amount = newBase.FromBase(price.Amount),
            }));

            decimal newBaseRate = newBase.Rate;
            await dbContext.Currencies.LoadAsync(cancellationToken);
            foreach (Currency currency in dbContext.Currencies.Local)
            {
                currency.Rate = Math.Round(currency.Rate / newBaseRate, RateDecimals, MidpointRounding.AwayFromZero);
            }
        }

        newBase.Rate = 1m;
        newBase.IsBase = true;
    }

    private async Task SaveWithBaseAsync(Guid? newBaseId, CancellationToken cancellationToken)
    {
        if (newBaseId is null)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return;
        }

        foreach (Currency formerBase in dbContext.Currencies.Local
            .Where(currency => currency.IsBase && currency.Id != newBaseId))
        {
            formerBase.IsBase = false;
        }

        IExecutionStrategy strategy = dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using IDbContextTransaction transaction =
                await dbContext.Database.BeginTransactionAsync(cancellationToken);

            await dbContext.Currencies
                .Where(currency => currency.IsBase && currency.Id != newBaseId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(currency => currency.IsBase, false), cancellationToken);

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });
    }

    private static string EscapeLikePattern(string text) =>
        text.Replace(LikeEscape, LikeEscape + LikeEscape, StringComparison.Ordinal)
            .Replace("%", LikeEscape + "%", StringComparison.Ordinal)
            .Replace("_", LikeEscape + "_", StringComparison.Ordinal);
}
