using System.ComponentModel.DataAnnotations;

namespace UP.Api.Products;

public sealed record TransferRouteRequest(
    [Required, MaxLength(200)] string From,
    [Required, MaxLength(200)] string To);
