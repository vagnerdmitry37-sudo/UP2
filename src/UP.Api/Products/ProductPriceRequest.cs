using System.ComponentModel.DataAnnotations;

namespace UP.Api.Products;

public sealed record ProductPriceRequest(
    Guid CurrencyId,
    [Range(0d, double.MaxValue)] decimal Amount);
