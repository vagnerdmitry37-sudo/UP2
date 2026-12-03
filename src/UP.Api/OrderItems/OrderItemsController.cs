using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using UP.Api.Ordering;
using UP.Application.OrderItems;
using UP.Application.Orders;
using UP.Domain.Orders;

namespace UP.Api.OrderItems;

[ApiController]
[Route(OrderItemRoutes.Base)]
public sealed class OrderItemsController(IOrderItemService orderItemService) : ControllerBase
{
    private const int MaxOrderItemsPerRequest = 100;

    [HttpPost]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<OrderItemResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<OrderItemResponse>>> Create(
        Guid orderId,
        [MinLength(1), MaxLength(MaxOrderItemsPerRequest)] IReadOnlyList<CreateOrderItemRequest> requests,
        CancellationToken cancellationToken)
    {
        OrderItemsResult result = await orderItemService.CreateAsync(
            orderId,
            [.. requests.Select(request => request.ToOrderItem())],
            cancellationToken);

        return result switch
        {
            { Error: null } => StatusCode(StatusCodes.Status201Created, result.Items.ToResponses()),
            { Error: OrderError.OrderNotFound or OrderError.ProductNotFound } => Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: result.ErrorDetail),
            _ => Problem(statusCode: StatusCodes.Status400BadRequest, detail: result.ErrorDetail),
        };
    }

    [HttpGet]
    [Authorize]
    [ProducesResponseType<OrderItemsPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderItemsPageResponse>> GetAll(
        Guid orderId,
        [FromQuery] GetOrderItemsRequest request,
        CancellationToken cancellationToken)
    {
        OrderItemsPage? page = await orderItemService.GetAllAsync(
            orderId,
            request.First,
            request.Rows,
            cancellationToken);

        if (page is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: $"Order {orderId} not found.");
        }

        return Ok(page.ToResponse());
    }

    [HttpGet(OrderItemRoutes.ByIds)]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<OrderItemResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<OrderItemResponse>>> GetByIds(
        Guid orderId,
        [FromQuery, Required, MinLength(1), MaxLength(MaxOrderItemsPerRequest)] Guid[] ids,
        CancellationToken cancellationToken)
    {
        Guid[] requestedIds = [.. ids.Distinct()];
        IReadOnlyList<OrderItem>? items = await orderItemService.GetByIdsAsync(
            orderId,
            requestedIds,
            cancellationToken);

        if (items is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: $"Order {orderId} not found.");
        }

        if (items.Count != requestedIds.Length)
        {
            IEnumerable<Guid> missingIds = requestedIds.Except(items.Select(item => item.Id));
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Order items not found: {string.Join(", ", missingIds)}");
        }

        return Ok(items.ToResponses());
    }

    [HttpPut]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<OrderItemResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<OrderItemResponse>>> Update(
        Guid orderId,
        [MinLength(1), MaxLength(MaxOrderItemsPerRequest)] IReadOnlyList<UpdateOrderItemRequest> requests,
        CancellationToken cancellationToken)
    {
        if (requests.DistinctBy(request => request.Id).Count() != requests.Count)
        {
            ModelState.AddModelError(string.Empty, "Each order item can appear only once.");
            return ValidationProblem(ModelState);
        }

        OrderItemsResult result = await orderItemService.UpdateAsync(
            orderId,
            [.. requests.Select(request => request.ToOrderItem())],
            cancellationToken);

        return result switch
        {
            { Error: null } => Ok(result.Items.ToResponses()),
            { Error: OrderError.OrderNotFound or OrderError.ItemNotFound or OrderError.ProductNotFound } => Problem(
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
        Guid orderId,
        [FromQuery, Required, MinLength(1), MaxLength(MaxOrderItemsPerRequest)] Guid[] ids,
        CancellationToken cancellationToken)
    {
        OrderItemsResult result = await orderItemService.DeleteAsync(
            orderId,
            [.. ids.Distinct()],
            cancellationToken);

        if (result.Error is not null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: result.ErrorDetail);
        }

        return NoContent();
    }

    [HttpPut(OrderItemRoutes.Order)]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Move(
        Guid orderId,
        MoveRequest request,
        CancellationToken cancellationToken)
    {
        if (!await orderItemService.MoveAsync(orderId, request.Id, request.TargetId, cancellationToken))
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: "The moved row is no longer in this list. Reload the list and try again.");
        }

        return NoContent();
    }
}
