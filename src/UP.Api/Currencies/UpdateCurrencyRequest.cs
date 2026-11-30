using System.ComponentModel.DataAnnotations;

namespace UP.Api.Currencies;

public sealed record UpdateCurrencyRequest(
    Guid Id,
    [Required, RegularExpression("^[A-Z]{3}$")] string Code,
    [Required, MaxLength(100)] string Name,
    [Required, MaxLength(5)] string Symbol,
    [Range(0.000001, 1_000_000_000)] decimal Rate,
    bool IsBase = false);
