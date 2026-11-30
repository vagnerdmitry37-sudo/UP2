using UP.Domain.Currencies;

namespace UP.Application.Currencies;

public sealed record CreateCurrenciesResult(
    IReadOnlyList<Currency> Created,
    IReadOnlyList<string> TakenCodes,
    BaseCurrencyBlock? BaseBlock = null);
