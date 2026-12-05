using System.ComponentModel.DataAnnotations;

using UP.Api.Translations;
using UP.Domain.Products;

namespace UP.Api.Products;

public sealed record UpdateProductRequest(
    Guid Id,
    [EnumDataType(typeof(ProductType))] ProductType Type,
    [EnumDataType(typeof(ProductStatus))] ProductStatus Status,
    [Range(1, 10080)] int? DurationMinutes,
    [Required, MinLength(1)] IReadOnlyList<ProductDepartureRequest> Departures,
    [Required, LocalizedText(200)] Dictionary<string, string> Name,
    [Required, LocalizedText(160)] Dictionary<string, string> SeoDescription,
    [Required, LocalizedText(200)] Dictionary<string, string> ShortDescription,
    [Required, LocalizedText(20000)] Dictionary<string, string> Description,
    [Required, LocalizedText(20000)] Dictionary<string, string> Included,
    [Required, LocalizedText(20000)] Dictionary<string, string> NotIncluded,
    [Required, LocalizedText(200)] Dictionary<string, string> From,
    [Required, LocalizedText(200)] Dictionary<string, string> To,
    [Required, MinLength(1)] IReadOnlyList<ProductPriceRequest> Prices,
    [Required] IReadOnlyList<Guid> MeetingPointIds,
    [Required] IReadOnlyList<Guid> VehicleIds)
    : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        ProductTypeFieldsValidation.Validate(Type, Departures, MeetingPointIds, VehicleIds);
}
