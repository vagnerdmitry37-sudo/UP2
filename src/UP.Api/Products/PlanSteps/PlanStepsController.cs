using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using UP.Api.Ordering;
using UP.Application.Products.PlanSteps;
using UP.Domain.Products;

namespace UP.Api.Products.PlanSteps;

[ApiController]
[Route(PlanStepRoutes.Base)]
public sealed class PlanStepsController(IPlanStepService planStepService) : ControllerBase
{
    private const int MaxPlanStepsPerRequest = 100;

    [HttpPost]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<PlanStepResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<PlanStepResponse>>> Create(
        Guid productId,
        [MinLength(1), MaxLength(MaxPlanStepsPerRequest)] IReadOnlyList<CreatePlanStepRequest> requests,
        CancellationToken cancellationToken)
    {
        PlanStepsResult result = await planStepService.CreateAsync(
            productId,
            [.. requests.Select(request => request.ToPlanStep())],
            cancellationToken);

        return result switch
        {
            { Error: null } => StatusCode(StatusCodes.Status201Created, result.Items.ToResponses()),
            { Error: PlanStepError.ProductNotFound } => Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: result.ErrorDetail),
            _ => Problem(statusCode: StatusCodes.Status400BadRequest, detail: result.ErrorDetail),
        };
    }

    [HttpGet]
    [Authorize]
    [ProducesResponseType<PlanStepsPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PlanStepsPageResponse>> GetAll(
        Guid productId,
        [FromQuery] GetPlanStepsRequest request,
        CancellationToken cancellationToken)
    {
        PlanStepsPage? page = await planStepService.GetAllAsync(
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

    [HttpGet(PlanStepRoutes.ByIds)]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<PlanStepResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<PlanStepResponse>>> GetByIds(
        Guid productId,
        [FromQuery, Required, MinLength(1), MaxLength(MaxPlanStepsPerRequest)] Guid[] ids,
        CancellationToken cancellationToken)
    {
        Guid[] requestedIds = [.. ids.Distinct()];
        IReadOnlyList<PlanStep>? steps = await planStepService.GetByIdsAsync(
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
    [ProducesResponseType<IReadOnlyList<PlanStepResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<PlanStepResponse>>> Update(
        Guid productId,
        [MinLength(1), MaxLength(MaxPlanStepsPerRequest)] IReadOnlyList<UpdatePlanStepRequest> requests,
        CancellationToken cancellationToken)
    {
        if (requests.DistinctBy(request => request.Id).Count() != requests.Count)
        {
            ModelState.AddModelError(string.Empty, "Each plan step can appear only once.");
            return ValidationProblem(ModelState);
        }

        PlanStepsResult result = await planStepService.UpdateAsync(
            productId,
            [.. requests.Select(request => request.ToPlanStep())],
            cancellationToken);

        return result switch
        {
            { Error: null } => Ok(result.Items.ToResponses()),
            { Error: PlanStepError.ProductNotFound or PlanStepError.StepNotFound } => Problem(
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
        [FromQuery, Required, MinLength(1), MaxLength(MaxPlanStepsPerRequest)] Guid[] ids,
        CancellationToken cancellationToken)
    {
        PlanStepsResult result = await planStepService.DeleteAsync(
            productId,
            [.. ids.Distinct()],
            cancellationToken);

        if (result.Error is not null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: result.ErrorDetail);
        }

        return NoContent();
    }

    [HttpPut(PlanStepRoutes.Order)]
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
        if (!await planStepService.MoveAsync(productId, request.Id, request.TargetId, cancellationToken))
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: "The moved row is no longer in this list. Reload the list and try again.");
        }

        return NoContent();
    }
}
