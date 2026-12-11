using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using UP.Application.Products;

namespace UP.Api.Products.KeyFields;

[ApiController]
[Route(ProductRoutes.KeyFields)]
[Authorize]
public sealed class ProductKeyFieldsController(IProductService productService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ProductKeyFieldsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductKeyFieldsResponse>> Get(Guid productId, CancellationToken cancellationToken)
    {
        ProductKeyFields? keyFields = await productService.GetKeyFieldsAsync(productId, cancellationToken);

        if (keyFields is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: $"Product {productId} not found.");
        }

        return Ok(keyFields.ToResponse());
    }

    [HttpPut]
    [ProducesResponseType<ProductKeyFieldsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductKeyFieldsResponse>> Update(
        Guid productId,
        UpdateProductKeyFieldsRequest request,
        CancellationToken cancellationToken)
    {
        ProductKeyFields? updated = await productService.UpdateKeyFieldsAsync(
            productId,
            request.Status,
            cancellationToken);

        if (updated is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: $"Product {productId} not found.");
        }

        return Ok(updated.ToResponse());
    }
}
