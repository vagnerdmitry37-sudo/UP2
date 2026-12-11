using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using UP.Api.Ordering;
using UP.Application.Products;
using UP.Domain.Products;

namespace UP.Api.Products;

[ApiController]
[Route(ProductRoutes.Base)]
public sealed class ProductsController(IProductService productService) : ControllerBase
{
    private const int MaxProductsPerRequest = 100;
    private const string PricesKey = "Prices";
    private const string TranslationsKey = "Translations";
    private const string TypeKey = "Type";
    private const string MeetingPointIdsKey = "MeetingPointIds";
    private const string VehicleIdsKey = "VehicleIds";

    [HttpPost]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<ProductDetailsResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<ProductDetailsResponse>>> Create(
        [MinLength(1), MaxLength(MaxProductsPerRequest)] IReadOnlyList<CreateProductRequest> requests,
        CancellationToken cancellationToken)
    {
        if (HasDuplicateCurrencies(requests.Select(request => request.Prices)))
        {
            return DuplicateCurrenciesProblem();
        }

        CreateProductsResult result = await productService.CreateAsync(
            [.. requests.Select(request => request.ToProduct())],
            cancellationToken);

        if (result.PricesError is { } pricesError)
        {
            return PricesProblem(pricesError);
        }

        if (result.TranslationsError is { } translationsError)
        {
            return TranslationsProblem(translationsError);
        }

        if (result.MissingMeetingPointIds.Count > 0)
        {
            return MeetingPointsProblem(result.MissingMeetingPointIds);
        }

        if (result.MissingVehicleIds.Count > 0)
        {
            return VehiclesProblem(result.MissingVehicleIds);
        }

        IReadOnlyList<ProductDetails> created = await productService.GetByIdsAsync(
            [.. result.Created.Select(product => product.Id)],
            publishedOnly: false,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, created.ToResponses());
    }

    [HttpGet]
    [ProducesResponseType<ProductsPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProductsPageResponse>> GetAll(
        [FromQuery] GetProductsRequest request,
        CancellationToken cancellationToken)
    {
        ProductsPage page = await productService.GetAllAsync(
            request.ToQuery(publishedOnly: !IsSignedIn),
            cancellationToken);

        return Ok(page.ToResponse(request.Language));
    }

    [HttpGet(ProductRoutes.ById)]
    [ProducesResponseType<PublicProductResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PublicProductResponse>> GetPublished(
        Guid id,
        [FromQuery(Name = "language"), RegularExpression("^[a-z]{2}$")] string? language,
        CancellationToken cancellationToken)
    {
        PublishedProduct? published = await productService.GetPublishedAsync(id, cancellationToken);

        if (published is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: $"Product {id} not found.");
        }

        return Ok(published.ToResponse(language));
    }

    [HttpGet(ProductRoutes.ByIds)]
    [ProducesResponseType<IReadOnlyList<ProductDetailsResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ProductDetailsResponse>>> GetByIds(
        [FromQuery, Required, MinLength(1), MaxLength(MaxProductsPerRequest)] Guid[] ids,
        CancellationToken cancellationToken)
    {
        Guid[] requestedIds = [.. ids.Distinct()];
        IReadOnlyList<ProductDetails> products = await productService.GetByIdsAsync(
            requestedIds,
            publishedOnly: !IsSignedIn,
            cancellationToken);

        if (products.Count != requestedIds.Length)
        {
            IEnumerable<Guid> missingIds = requestedIds.Except(products.Select(details => details.Product.Id));
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Products not found: {string.Join(", ", missingIds)}");
        }

        return Ok(products.ToResponses());
    }

    [HttpPut]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<ProductDetailsResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ProductDetailsResponse>>> Update(
        [MinLength(1), MaxLength(MaxProductsPerRequest)] IReadOnlyList<UpdateProductRequest> requests,
        CancellationToken cancellationToken)
    {
        if (requests.DistinctBy(request => request.Id).Count() != requests.Count)
        {
            ModelState.AddModelError(string.Empty, "Each product can appear only once.");
            return ValidationProblem(ModelState);
        }

        if (HasDuplicateCurrencies(requests.Select(request => request.Prices)))
        {
            return DuplicateCurrenciesProblem();
        }

        UpdateProductsResult result = await productService.UpdateAsync(
            [.. requests.Select(request => request.ToProduct())],
            cancellationToken);

        if (result.MissingIds.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Products not found: {string.Join(", ", result.MissingIds)}");
        }

        if (result.TypeChangedIds.Count > 0)
        {
            ModelState.AddModelError(
                TypeKey,
                $"The type of a saved product can't be changed: {string.Join(", ", result.TypeChangedIds)}");
            return ValidationProblem(ModelState);
        }

        if (result.PricesError is { } pricesError)
        {
            return PricesProblem(pricesError);
        }

        if (result.TranslationsError is { } translationsError)
        {
            return TranslationsProblem(translationsError);
        }

        if (result.MissingMeetingPointIds.Count > 0)
        {
            return MeetingPointsProblem(result.MissingMeetingPointIds);
        }

        if (result.MissingVehicleIds.Count > 0)
        {
            return VehiclesProblem(result.MissingVehicleIds);
        }

        IReadOnlyList<ProductDetails> updated = await productService.GetByIdsAsync(
            [.. result.Updated.Select(product => product.Id)],
            publishedOnly: false,
            cancellationToken);

        return Ok(updated.ToResponses());
    }

    [HttpPut(ProductRoutes.Status)]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatus(
        Guid id,
        UpdateProductStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (!await productService.UpdateStatusAsync(id, request.Status, cancellationToken))
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: $"Product {id} not found.");
        }

        return NoContent();
    }

    [HttpPost(ProductRoutes.Copies)]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<ProductDetailsResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ProductDetailsResponse>>> Copy(
        [FromQuery, Required, MinLength(1), MaxLength(MaxProductsPerRequest)] Guid[] ids,
        CancellationToken cancellationToken)
    {
        CopyProductsResult result = await productService.CopyAsync([.. ids.Distinct()], cancellationToken);

        if (result.MissingIds.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Products not found: {string.Join(", ", result.MissingIds)}");
        }

        IReadOnlyList<ProductDetails> copies = await productService.GetByIdsAsync(
            [.. result.Created.Select(product => product.Id)],
            publishedOnly: false,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, copies.ToResponses());
    }

    [HttpDelete]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(
        [FromQuery, Required, MinLength(1), MaxLength(MaxProductsPerRequest)] Guid[] ids,
        CancellationToken cancellationToken)
    {
        DeleteProductsResult result = await productService.DeleteAsync([.. ids.Distinct()], cancellationToken);

        if (result.MissingIds.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Products not found: {string.Join(", ", result.MissingIds)}");
        }

        if (result.IdsInOrders.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: $"Products are used in orders: {string.Join(", ", result.IdsInOrders)}");
        }

        return NoContent();
    }

    private bool IsSignedIn => User.Identity?.IsAuthenticated == true;

    private static bool HasDuplicateCurrencies(IEnumerable<IReadOnlyList<ProductPriceRequest>> priceLists) =>
        priceLists.Any(prices => prices.DistinctBy(price => price.CurrencyId).Count() != prices.Count);

    private ActionResult DuplicateCurrenciesProblem()
    {
        ModelState.AddModelError(PricesKey, "Each currency can have only one price.");
        return ValidationProblem(ModelState);
    }

    private ActionResult PricesProblem(ProductPricesError error)
    {
        string message = error switch
        {
            { MissingCurrencyIds.Count: > 0 } =>
                $"Currencies not found: {string.Join(", ", error.MissingCurrencyIds)}",
            { BaseCurrencyCode: null } => "Add a base currency before pricing products.",
            _ => $"Enter a price in the base currency ({error.BaseCurrencyCode}).",
        };

        ModelState.AddModelError(PricesKey, message);
        return ValidationProblem(ModelState);
    }

    private ActionResult MeetingPointsProblem(IReadOnlyList<Guid> missingMeetingPointIds)
    {
        ModelState.AddModelError(MeetingPointIdsKey, $"Meeting points not found: {string.Join(", ", missingMeetingPointIds)}");
        return ValidationProblem(ModelState);
    }

    private ActionResult VehiclesProblem(IReadOnlyList<Guid> missingVehicleIds)
    {
        ModelState.AddModelError(VehicleIdsKey, $"Vehicles not found: {string.Join(", ", missingVehicleIds)}");
        return ValidationProblem(ModelState);
    }

    private ActionResult TranslationsProblem(ProductTranslationsError error)
    {
        string message = error switch
        {
            { UnknownLanguageCodes.Count: > 0 } =>
                $"Languages not found: {string.Join(", ", error.UnknownLanguageCodes)}",
            { DefaultLanguageCode: null } => "Add a default language before creating products.",
            _ => $"Enter every required text in {string.Join(", ", error.IncompleteLanguageCodes)}. "
                + $"The default language ({error.DefaultLanguageCode}) always needs them.",
        };

        ModelState.AddModelError(TranslationsKey, message);
        return ValidationProblem(ModelState);
    }

    [HttpPut(ProductRoutes.Order)]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Move(
        MoveRequest request,
        CancellationToken cancellationToken)
    {
        if (!await productService.MoveAsync(request.Id, request.TargetId, cancellationToken))
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: "The moved row is no longer in this list. Reload the list and try again.");
        }

        return NoContent();
    }
}
