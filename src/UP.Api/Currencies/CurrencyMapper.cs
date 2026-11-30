using Riok.Mapperly.Abstractions;

using UP.Application.Currencies;
using UP.Domain.Currencies;

namespace UP.Api.Currencies;

[Mapper]
internal static partial class CurrencyMapper
{
    [MapperIgnoreTarget(nameof(Currency.Id))]
    [MapperIgnoreTarget(nameof(Currency.CreatedAt))]
    [MapperIgnoreTarget(nameof(Currency.IsBase))]
    public static partial Currency ToCurrency(this CreateCurrencyRequest request);

    [MapperIgnoreTarget(nameof(Currency.CreatedAt))]
    [MapperIgnoreTarget(nameof(Currency.IsBase))]
    public static partial Currency ToCurrency(this UpdateCurrencyRequest request);

    public static partial CurrencyResponse ToResponse(this Currency currency);

    public static partial IReadOnlyList<CurrencyResponse> ToResponses(this IReadOnlyList<Currency> currencies);

    public static partial CurrenciesPageResponse ToResponse(this CurrenciesPage page);
}
