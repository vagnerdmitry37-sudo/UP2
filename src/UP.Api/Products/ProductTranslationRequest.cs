using System.ComponentModel.DataAnnotations;

namespace UP.Api.Products;

public sealed record ProductTranslationRequest(
    Guid LanguageId,
    [Required, MaxLength(200)] string Name,
    [Required, MaxLength(160)] string SeoDescription,
    [Required(AllowEmptyStrings = true), MaxLength(200)] string ShortDescription = "",
    TransferRouteRequest? Route = null);
