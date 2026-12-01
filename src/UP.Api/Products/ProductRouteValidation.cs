using System.ComponentModel.DataAnnotations;

using UP.Domain.Products;

namespace UP.Api.Products;

internal static class ProductRouteValidation
{
    public static IEnumerable<ValidationResult> Validate(
        ProductType type,
        TransferRouteRequest? route,
        IReadOnlyList<ProductTranslationRequest> translations)
    {
        bool typeHasRoute = ProductTypeRules.HasRoute(type);

        if (typeHasRoute && route is null)
        {
            yield return new ValidationResult("Route is required for this product type.", ["Route"]);
        }

        if (!typeHasRoute && route is not null)
        {
            yield return new ValidationResult("Route is allowed only for transfers.", ["Route"]);
        }

        if (!typeHasRoute && translations.Any(translation => translation.Route is not null))
        {
            yield return new ValidationResult("Translated route is allowed only for transfers.", ["Translations"]);
        }
    }
}
