using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using UP.Application.MvpSchedules;
using UP.Domain.MvpSchedules;

namespace UP.Api.MvpSchedules;

[ApiController]
[Route(MvpScheduleRoutes.Base)]
[Authorize]
public sealed class MvpScheduleController(IMvpScheduleService mvpScheduleService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<MvpScheduleResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MvpScheduleResponse>> Get(Guid productId, CancellationToken cancellationToken)
    {
        MvpSchedule? schedule = await mvpScheduleService.GetAsync(productId, cancellationToken);

        if (schedule is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: $"Product {productId} has no schedule.");
        }

        return Ok(schedule.ToResponse());
    }

    [HttpPut]
    [ProducesResponseType<MvpScheduleResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MvpScheduleResponse>> Update(
        Guid productId,
        UpdateMvpScheduleRequest request,
        CancellationToken cancellationToken)
    {
        MvpSchedule schedule = request.ToMvpSchedule();
        schedule.ProductId = productId;

        MvpSchedule? savedSchedule = await mvpScheduleService.CreateOrUpdateAsync(schedule, cancellationToken);

        if (savedSchedule is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: $"Product {productId} not found.");
        }

        return Ok(savedSchedule.ToResponse());
    }
}
