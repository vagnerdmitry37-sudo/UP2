using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using UP.Api.Ordering;
using UP.Application.Orders;
using UP.Domain.Orders;

namespace UP.Api.Orders;

[ApiController]
[Route(OrderRoutes.Base)]
public sealed class OrdersController(IOrderService orderService) : ControllerBase
{
    private const int MaxOrdersPerRequest = 100;

    [HttpPost]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<OrderResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<OrderResponse>>> Create(
        [MinLength(1), MaxLength(MaxOrdersPerRequest)] IReadOnlyList<CreateOrderRequest> requests,
        CancellationToken cancellationToken)
    {
        CreateOrdersResult result = await orderService.CreateAsync(
            [.. requests.Select(request => request.ToOrder())],
            cancellationToken);

        return result switch
        {
            { Error: null } => StatusCode(StatusCodes.Status201Created, result.Created.ToResponses()),
            { Error: OrderError.CustomerNotFound or OrderError.ProductNotFound } => Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: result.ErrorDetail),
            _ => Problem(statusCode: StatusCodes.Status400BadRequest, detail: result.ErrorDetail),
        };
    }

    [HttpPut]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<OrderResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<OrderResponse>>> Update(
        [MinLength(1), MaxLength(MaxOrdersPerRequest)] IReadOnlyList<UpdateOrderRequest> requests,
        CancellationToken cancellationToken)
    {
        if (requests.DistinctBy(request => request.Id).Count() != requests.Count)
        {
            ModelState.AddModelError(string.Empty, "Each order can appear only once.");
            return ValidationProblem(ModelState);
        }

        UpdateOrdersResult result = await orderService.UpdateAsync(
            [.. requests.Select(request => request.ToOrder())],
            cancellationToken);

        if (result.MissingOrderIds.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Orders not found: {string.Join(", ", result.MissingOrderIds)}");
        }

        if (result.MissingCustomerIds.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Customers not found: {string.Join(", ", result.MissingCustomerIds)}");
        }

        return Ok(result.Updated.ToResponses());
    }

    [HttpGet(OrderRoutes.ById)]
    [Authorize]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        Order? order = await orderService.GetAsync(id, cancellationToken);

        if (order is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: $"Order {id} not found.");
        }

        return Ok(order.ToResponse());
    }

    [HttpGet(OrderRoutes.ByIds)]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<OrderResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<OrderResponse>>> GetByIds(
        [FromQuery, Required, MinLength(1), MaxLength(MaxOrdersPerRequest)] Guid[] ids,
        CancellationToken cancellationToken)
    {
        Guid[] requestedIds = [.. ids.Distinct()];
        IReadOnlyList<Order> orders = await orderService.GetByIdsAsync(requestedIds, cancellationToken);

        if (orders.Count != requestedIds.Length)
        {
            IEnumerable<Guid> missingIds = requestedIds.Except(orders.Select(order => order.Id));
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Orders not found: {string.Join(", ", missingIds)}");
        }

        return Ok(orders.ToResponses());
    }

    [HttpGet]
    [Authorize]
    [ProducesResponseType<OrdersPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<OrdersPageResponse>> GetAll(
        [FromQuery] GetOrdersRequest request,
        CancellationToken cancellationToken)
    {
        OrdersPage page = await orderService.GetAllAsync(request.First, request.Rows, cancellationToken);

        return Ok(page.ToResponse());
    }

    [HttpDelete]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        [FromQuery, Required, MinLength(1), MaxLength(MaxOrdersPerRequest)] Guid[] ids,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<Guid> missingIds = await orderService.DeleteAsync([.. ids.Distinct()], cancellationToken);

        if (missingIds.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Orders not found: {string.Join(", ", missingIds)}");
        }

        return NoContent();
    }

    [HttpPut(OrderRoutes.Order)]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Move(
        MoveRequest request,
        CancellationToken cancellationToken)
    {
        if (!await orderService.MoveAsync(request.Id, request.TargetId, cancellationToken))
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: "The moved row is no longer in this list. Reload the list and try again.");
        }

        return NoContent();
    }
}
