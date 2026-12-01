using System.ComponentModel.DataAnnotations;

using UP.Domain.Products;

namespace UP.Api.Products;

public sealed record UpdateProductRequest(
    Guid Id,
    [EnumDataType(typeof(ProductType))] ProductType Type,
    [Required, MaxLength(200)] string Name,
    [Required, MaxLength(160)] string SeoDescription,
    [Required, MinLength(1)] IReadOnlyList<ProductPriceRequest> Prices,
    [Required(AllowEmptyStrings = true), MaxLength(200)] string ShortDescription = "",
    TransferRouteRequest? Route = null)
    : IValidatableObject
{
    [MaxLength(100)]
    public IReadOnlyList<ProductTranslationRequest> Translations { get; init; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        ProductRouteValidation.Validate(Type, Route, Translations);
}
