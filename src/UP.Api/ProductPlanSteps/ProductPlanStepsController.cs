using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using UP.Api.Ordering;
using UP.Application.ProductPlanSteps;
using UP.Domain.Products;

namespace UP.Api.ProductPlanSteps;

[ApiController]
[Route(ProductPlanStepRoutes.Base)]
public sealed class ProductPlanStepsController(IProductPlanStepService productPlanStepService) : ControllerBase
{
    private const int MaxProductPlanStepsPerRequest = 100;

    [HttpPost]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<ProductPlanStepResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ProductPlanStepResponse>>> Create(
        Guid productId,
        [MinLength(1), MaxLength(MaxProductPlanStepsPerRequest)] IReadOnlyList<CreateProductPlanStepRequest> requests,
        CancellationToken cancellationToken)
    {
        ProductPlanStepsResult result = await productPlanStepService.CreateAsync(
            productId,
            [.. requests.Select(request => request.ToProductPlanStep())],
            cancellationToken);

        return result switch
        {
            { Error: null } => StatusCode(StatusCodes.Status201Created, result.Items.ToResponses()),
            { Error: ProductPlanStepError.ProductNotFound } => Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: result.ErrorDetail),
            _ => Problem(statusCode: StatusCodes.Status400BadRequest, detail: result.ErrorDetail),
        };
    }

    [HttpGet]
    [Authorize]
    [ProducesResponseType<ProductPlanStepsPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductPlanStepsPageResponse>> GetAll(
        Guid productId,
        [FromQuery] GetProductPlanStepsRequest request,
        CancellationToken cancellationToken)
    {
        ProductPlanStepsPage? page = await productPlanStepService.GetAllAsync(
            productId,
            request.First,
            request.Rows,
            cancellationToken);

        if (page is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: $"Product {productId} not found.");
        }

        return Ok(page.ToResponse());
    }

    [HttpGet(ProductPlanStepRoutes.ByIds)]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<ProductPlanStepResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ProductPlanStepResponse>>> GetByIds(
        Guid productId,
        [FromQuery, Required, MinLength(1), MaxLength(MaxProductPlanStepsPerRequest)] Guid[] ids,
        CancellationToken cancellationToken)
    {
        Guid[] requestedIds = [.. ids.Distinct()];
        IReadOnlyList<ProductPlanStep>? steps = await productPlanStepService.GetByIdsAsync(
            productId,
            requestedIds,
            cancellationToken);

        if (steps is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: $"Product {productId} not found.");
        }

        if (steps.Count != requestedIds.Length)
        {
            IEnumerable<Guid> missingIds = requestedIds.Except(steps.Select(step => step.Id));
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Plan steps not found: {string.Join(", ", missingIds)}");
        }

        return Ok(steps.ToResponses());
    }

    [HttpPut]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<ProductPlanStepResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ProductPlanStepResponse>>> Update(
        Guid productId,
        [MinLength(1), MaxLength(MaxProductPlanStepsPerRequest)] IReadOnlyList<UpdateProductPlanStepRequest> requests,
        CancellationToken cancellationToken)
    {
        if (requests.DistinctBy(request => request.Id).Count() != requests.Count)
        {
            ModelState.AddModelError(string.Empty, "Each plan step can appear only once.");
            return ValidationProblem(ModelState);
        }

        ProductPlanStepsResult result = await productPlanStepService.UpdateAsync(
            productId,
            [.. requests.Select(request => request.ToProductPlanStep())],
            cancellationToken);

        return result switch
        {
            { Error: null } => Ok(result.Items.ToResponses()),
            { Error: ProductPlanStepError.ProductNotFound or ProductPlanStepError.StepNotFound } => Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: result.ErrorDetail),
            _ => Problem(statusCode: StatusCodes.Status400BadRequest, detail: result.ErrorDetail),
        };
    }

    [HttpDelete]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        Guid productId,
        [FromQuery, Required, MinLength(1), MaxLength(MaxProductPlanStepsPerRequest)] Guid[] ids,
        CancellationToken cancellationToken)
    {
        ProductPlanStepsResult result = await productPlanStepService.DeleteAsync(
            productId,
            [.. ids.Distinct()],
            cancellationToken);

        if (result.Error is not null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: result.ErrorDetail);
        }

        return NoContent();
    }

    [HttpPut(ProductPlanStepRoutes.Order)]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Move(
        Guid productId,
        MoveRequest request,
        CancellationToken cancellationToken)
    {
        if (!await productPlanStepService.MoveAsync(productId, request.Id, request.TargetId, cancellationToken))
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: "The moved row is no longer in this list. Reload the list and try again.");
        }

        return NoContent();
    }
}
