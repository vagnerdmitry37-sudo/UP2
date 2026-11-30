using UP.Domain.Currencies;

namespace UP.Application.Currencies;

public sealed record UpdateCurrenciesResult(
    IReadOnlyList<Currency> Updated,
    IReadOnlyList<Guid> MissingIds,
    IReadOnlyList<string> TakenCodes,
    BaseCurrencyBlock? BaseBlock = null);
