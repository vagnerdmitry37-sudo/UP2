using System.ComponentModel.DataAnnotations;

namespace UP.Api.Currencies;

public sealed record UpdateBaseCurrencyRequest([Required] Guid CurrencyId);
