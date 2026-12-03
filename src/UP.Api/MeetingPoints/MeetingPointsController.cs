using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using UP.Api.Ordering;
using UP.Application.MeetingPoints;

namespace UP.Api.MeetingPoints;

[ApiController]
[Route(MeetingPointRoutes.Base)]
[Authorize]
public sealed class MeetingPointsController(IMeetingPointService meetingPointService) : ControllerBase
{
    private const int MaxMeetingPointsPerRequest = 100;
    private const string TranslationsKey = "Translations";

    [HttpPost]
    [ProducesResponseType<IReadOnlyList<MeetingPointDetailsResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<MeetingPointDetailsResponse>>> Create(
        [MinLength(1), MaxLength(MaxMeetingPointsPerRequest)] IReadOnlyList<CreateMeetingPointRequest> requests,
        CancellationToken cancellationToken)
    {
        CreateMeetingPointsResult result = await meetingPointService.CreateAsync(
            [.. requests.Select(request => request.ToMeetingPoint())],
            cancellationToken);

        if (result.TranslationsError is { } translationsError)
        {
            return TranslationsProblem(translationsError);
        }

        IReadOnlyList<MeetingPointDetails> created = await meetingPointService.GetByIdsAsync(
            [.. result.Created.Select(meetingPoint => meetingPoint.Id)],
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, created.ToResponses());
    }

    [HttpGet]
    [ProducesResponseType<MeetingPointsPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<MeetingPointsPageResponse>> GetAll(
        [FromQuery] GetMeetingPointsRequest request,
        CancellationToken cancellationToken)
    {
        MeetingPointsPage page = await meetingPointService.GetAllAsync(
            request.First,
            request.Rows,
            request.GlobalFilter,
            cancellationToken);

        return Ok(page.ToResponse());
    }

    [HttpGet(MeetingPointRoutes.ByIds)]
    [ProducesResponseType<IReadOnlyList<MeetingPointDetailsResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<MeetingPointDetailsResponse>>> GetByIds(
        [FromQuery, Required, MinLength(1), MaxLength(MaxMeetingPointsPerRequest)] Guid[] ids,
        CancellationToken cancellationToken)
    {
        Guid[] requestedIds = [.. ids.Distinct()];
        IReadOnlyList<MeetingPointDetails> meetingPoints =
            await meetingPointService.GetByIdsAsync(requestedIds, cancellationToken);

        if (meetingPoints.Count != requestedIds.Length)
        {
            IEnumerable<Guid> missingIds =
                requestedIds.Except(meetingPoints.Select(details => details.MeetingPoint.Id));
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Meeting points not found: {string.Join(", ", missingIds)}");
        }

        return Ok(meetingPoints.ToResponses());
    }

    [HttpPut]
    [ProducesResponseType<IReadOnlyList<MeetingPointDetailsResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<MeetingPointDetailsResponse>>> Update(
        [MinLength(1), MaxLength(MaxMeetingPointsPerRequest)] IReadOnlyList<UpdateMeetingPointRequest> requests,
        CancellationToken cancellationToken)
    {
        if (requests.DistinctBy(request => request.Id).Count() != requests.Count)
        {
            ModelState.AddModelError(string.Empty, "Each meeting point can appear only once.");
            return ValidationProblem(ModelState);
        }

        UpdateMeetingPointsResult result = await meetingPointService.UpdateAsync(
            [.. requests.Select(request => request.ToMeetingPoint())],
            cancellationToken);

        if (result.MissingIds.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Meeting points not found: {string.Join(", ", result.MissingIds)}");
        }

        if (result.TranslationsError is { } translationsError)
        {
            return TranslationsProblem(translationsError);
        }

        IReadOnlyList<MeetingPointDetails> updated = await meetingPointService.GetByIdsAsync(
            [.. result.Updated.Select(meetingPoint => meetingPoint.Id)],
            cancellationToken);

        return Ok(updated.ToResponses());
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(
        [FromQuery, Required, MinLength(1), MaxLength(MaxMeetingPointsPerRequest)] Guid[] ids,
        CancellationToken cancellationToken)
    {
        DeleteMeetingPointsResult result = await meetingPointService.DeleteAsync([.. ids.Distinct()], cancellationToken);

        if (result.MissingIds.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Meeting points not found: {string.Join(", ", result.MissingIds)}");
        }

        if (result.IdsInProducts.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: $"Meeting points are used by products: {string.Join(", ", result.IdsInProducts)}");
        }

        return NoContent();
    }

    private ActionResult TranslationsProblem(MeetingPointTranslationsError error)
    {
        string message = error switch
        {
            { UnknownLanguageCodes.Count: > 0 } =>
                $"Languages not found: {string.Join(", ", error.UnknownLanguageCodes)}",
            { DefaultLanguageCode: null } => "Add a default language before creating meeting points.",
            _ => $"Enter a name in {string.Join(", ", error.IncompleteLanguageCodes)}. "
                + $"The default language ({error.DefaultLanguageCode}) always needs one.",
        };

        ModelState.AddModelError(TranslationsKey, message);
        return ValidationProblem(ModelState);
    }

    [HttpPut(MeetingPointRoutes.Order)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Move(
        MoveRequest request,
        CancellationToken cancellationToken)
    {
        if (!await meetingPointService.MoveAsync(request.Id, request.TargetId, cancellationToken))
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: "The moved row is no longer in this list. Reload the list and try again.");
        }

        return NoContent();
    }
}
