using Microsoft.EntityFrameworkCore;

using UP.Application.Currencies;
using UP.Domain.Currencies;
using UP.Infrastructure.Persistence;

namespace UP.Infrastructure.Currencies;

internal sealed class CurrencyService(AppDbContext dbContext, TimeProvider timeProvider) : ICurrencyService
{
    private const string LikeEscape = @"\";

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

        DateTimeOffset now = timeProvider.GetUtcNow();
        foreach (Currency currency in currencies)
        {
            currency.Id = Guid.CreateVersion7();
            currency.CreatedAt = now;
        }

        dbContext.Currencies.AddRange(currencies);
        await dbContext.SaveChangesAsync(cancellationToken);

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
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return new UpdateCurrenciesResult(
            [.. ids.Select(id => existingCurrencies.First(currency => currency.Id == id))],
            [],
            []);
    }

    public async Task<IReadOnlyList<Guid>> DeleteAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken)
    {
        List<Currency> existingCurrencies = await dbContext.Currencies
            .Where(currency => ids.Contains(currency.Id))
            .ToListAsync(cancellationToken);
        List<Guid> missingIds = [.. ids.Except(existingCurrencies.Select(currency => currency.Id))];

        if (missingIds.Count > 0)
        {
            return missingIds;
        }

        dbContext.Currencies.RemoveRange(existingCurrencies);
        await dbContext.SaveChangesAsync(cancellationToken);

        return [];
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
            .OrderBy(currency => currency.Code)
            .Skip(first)
            .Take(rows)
            .ToListAsync(cancellationToken);

        return new CurrenciesPage(items, totalRecords);
    }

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

    private static string EscapeLikePattern(string text) =>
        text.Replace(LikeEscape, LikeEscape + LikeEscape, StringComparison.Ordinal)
            .Replace("%", LikeEscape + "%", StringComparison.Ordinal)
            .Replace("_", LikeEscape + "_", StringComparison.Ordinal);
}
