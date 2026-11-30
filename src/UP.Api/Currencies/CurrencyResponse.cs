namespace UP.Api.Currencies;

public sealed record CurrencyResponse(
    Guid Id,
    string Code,
    string Name,
    string Symbol,
    bool IsBase,
    decimal Rate,
    DateTimeOffset CreatedAt);
