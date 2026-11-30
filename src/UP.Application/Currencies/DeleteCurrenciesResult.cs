namespace UP.Application.Currencies;

public sealed record DeleteCurrenciesResult(
    IReadOnlyList<Guid> MissingIds,
    string? BaseCode,
    IReadOnlyList<string> CodesInPrices);
