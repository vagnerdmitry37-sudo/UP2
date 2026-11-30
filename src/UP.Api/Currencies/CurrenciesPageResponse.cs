namespace UP.Api.Currencies;

public sealed record CurrenciesPageResponse(IReadOnlyList<CurrencyResponse> Items, int TotalRecords);
