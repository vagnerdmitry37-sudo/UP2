using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using UP.Application.Products.Schedules;
using UP.Domain.Schedules;

namespace UP.Api.Products.Schedules;

[ApiController]
[Route(ScheduleRoutes.Base)]
[Authorize]
public sealed class ScheduleController(IScheduleService scheduleService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ScheduleResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ScheduleResponse>> Get(Guid productId, CancellationToken cancellationToken)
    {
        Schedule? schedule = await scheduleService.GetAsync(productId, cancellationToken);

        if (schedule is null)
        {
            return NoContent();
        }

        return Ok(schedule.ToResponse());
    }

    [HttpPut]
    [ProducesResponseType<ScheduleResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ScheduleResponse>> Update(
        Guid productId,
        UpdateScheduleRequest request,
        CancellationToken cancellationToken)
    {
        Schedule schedule = request.ToSchedule();
        schedule.ProductId = productId;

        Schedule? savedSchedule = await scheduleService.CreateOrUpdateAsync(schedule, cancellationToken);

        if (savedSchedule is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: $"Product {productId} not found.");
        }

        return Ok(savedSchedule.ToResponse());
    }

    [HttpGet(ScheduleRoutes.Departures)]
    [ProducesResponseType<IReadOnlyList<ScheduledDepartureResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ScheduledDepartureResponse>>> GetDepartures(
        Guid productId,
        [FromQuery] GetDeparturesRequest request,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<ScheduledDeparture>? departures = await scheduleService.GetDeparturesAsync(
            productId,
            request.From,
            request.To,
            cancellationToken);

        if (departures is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: $"Product {productId} not found.");
        }

        return Ok(departures.ToResponses());
    }
}
