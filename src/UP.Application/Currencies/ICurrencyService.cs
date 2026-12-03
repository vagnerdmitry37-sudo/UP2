using UP.Domain.Currencies;

namespace UP.Application.Currencies;

public interface ICurrencyService
{
    Task<CreateCurrenciesResult> CreateAsync(IReadOnlyList<Currency> currencies, CancellationToken cancellationToken);

    Task<UpdateCurrenciesResult> UpdateAsync(IReadOnlyList<Currency> currencies, CancellationToken cancellationToken);

    Task<Currency?> UpdateBaseCurrencyAsync(Guid id, CancellationToken cancellationToken);

    Task<DeleteCurrenciesResult> DeleteAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken);

    Task<CurrenciesPage> GetAllAsync(int first, int rows, string? globalFilter, CancellationToken cancellationToken);

    Task<IReadOnlyList<Currency>> GetByIdsAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken);

    Task<bool> MoveAsync(Guid id, Guid targetId, CancellationToken cancellationToken);
}
