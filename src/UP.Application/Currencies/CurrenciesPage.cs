using UP.Domain.Currencies;

namespace UP.Application.Currencies;

public sealed record CurrenciesPage(IReadOnlyList<Currency> Items, int TotalRecords);
