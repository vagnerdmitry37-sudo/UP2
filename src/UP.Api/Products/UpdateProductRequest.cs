using System.ComponentModel.DataAnnotations;

using UP.Domain.Products;

namespace UP.Api.Products;

public sealed record UpdateProductRequest(
    Guid Id,
    [EnumDataType(typeof(ProductType))] ProductType Type,
    [Required, LocalizedText(200)] Dictionary<string, string> Name,
    [Required, LocalizedText(160)] Dictionary<string, string> SeoDescription,
    [Required, LocalizedText(200)] Dictionary<string, string> ShortDescription,
    [Required, MinLength(1)] IReadOnlyList<ProductPriceRequest> Prices,
    IndividualTransferRequest? IndividualTransfer = null)
    : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        ProductTypeFieldsValidation.Validate(Type, IndividualTransfer);
}
