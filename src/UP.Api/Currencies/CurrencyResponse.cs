namespace UP.Api.Currencies;

public sealed record CurrencyResponse(
    Guid Id,
    string Code,
    string Name,
    string Symbol,
    bool IsBase,
    DateTimeOffset CreatedAt);
