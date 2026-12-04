using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using UP.Api.Ordering;
using UP.Application.Languages;
using UP.Domain.Languages;

namespace UP.Api.Languages;

[ApiController]
[Route(LanguageRoutes.Base)]
[Authorize]
public sealed class LanguagesController(ILanguageService languageService) : ControllerBase
{
    private const int MaxLanguagesPerRequest = 100;

    [HttpPost]
    [ProducesResponseType<IReadOnlyList<LanguageResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<IReadOnlyList<LanguageResponse>>> Create(
        [MinLength(1), MaxLength(MaxLanguagesPerRequest)] IReadOnlyList<CreateLanguageRequest> requests,
        CancellationToken cancellationToken)
    {
        if (requests.DistinctBy(request => request.Code).Count() != requests.Count)
        {
            ModelState.AddModelError(string.Empty, "Each code can appear only once.");
            return ValidationProblem(ModelState);
        }

        CreateLanguagesResult result = await languageService.CreateAsync(
            [.. requests.Select(request => request.ToLanguage())],
            cancellationToken);

        if (result.TakenCodes.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: $"Codes already used by other languages: {string.Join(", ", result.TakenCodes)}");
        }

        return StatusCode(StatusCodes.Status201Created, result.Created.ToResponses());
    }

    [HttpPut]
    [ProducesResponseType<IReadOnlyList<LanguageResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<LanguageResponse>>> Update(
        [MinLength(1), MaxLength(MaxLanguagesPerRequest)] IReadOnlyList<UpdateLanguageRequest> requests,
        CancellationToken cancellationToken)
    {
        if (requests.DistinctBy(request => request.Id).Count() != requests.Count)
        {
            ModelState.AddModelError(string.Empty, "Each language can appear only once.");
            return ValidationProblem(ModelState);
        }

        UpdateLanguagesResult result = await languageService.UpdateAsync(
            [.. requests.Select(request => request.ToLanguage())],
            cancellationToken);

        if (result.MissingIds.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Languages not found: {string.Join(", ", result.MissingIds)}");
        }

        return Ok(result.Updated.ToResponses());
    }

    [HttpPut(LanguageRoutes.DefaultLanguage)]
    [ProducesResponseType<LanguageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LanguageResponse>> UpdateDefaultLanguage(
        UpdateDefaultLanguageRequest request,
        CancellationToken cancellationToken)
    {
        UpdateDefaultLanguageResult result =
            await languageService.UpdateDefaultLanguageAsync(request.LanguageId, cancellationToken);

        if (result.DefaultLanguage is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Language not found: {request.LanguageId}");
        }

        if (result.ProductNamesWithoutTranslation.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: $"Products without a {result.DefaultLanguage.Code} translation: "
                    + string.Join(", ", result.ProductNamesWithoutTranslation));
        }

        if (result.MeetingPointNamesWithoutTranslation.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: $"Meeting points without a {result.DefaultLanguage.Code} name: "
                    + string.Join(", ", result.MeetingPointNamesWithoutTranslation));
        }

        if (result.VehicleNamesWithoutTranslation.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: $"Vehicles without a {result.DefaultLanguage.Code} name: "
                    + string.Join(", ", result.VehicleNamesWithoutTranslation));
        }

        return Ok(result.DefaultLanguage.ToResponse());
    }

    [HttpGet]
    [ProducesResponseType<LanguagesPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LanguagesPageResponse>> GetAll(
        [FromQuery] GetLanguagesRequest request,
        CancellationToken cancellationToken)
    {
        LanguagesPage page = await languageService.GetAllAsync(
            request.First,
            request.Rows,
            request.GlobalFilter,
            cancellationToken);

        return Ok(page.ToResponse());
    }

    [HttpGet(LanguageRoutes.ByIds)]
    [ProducesResponseType<IReadOnlyList<LanguageResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<LanguageResponse>>> GetByIds(
        [FromQuery, Required, MinLength(1), MaxLength(MaxLanguagesPerRequest)] Guid[] ids,
        CancellationToken cancellationToken)
    {
        Guid[] requestedIds = [.. ids.Distinct()];
        IReadOnlyList<Language> languages = await languageService.GetByIdsAsync(requestedIds, cancellationToken);

        if (languages.Count != requestedIds.Length)
        {
            IEnumerable<Guid> missingIds = requestedIds.Except(languages.Select(language => language.Id));
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Languages not found: {string.Join(", ", missingIds)}");
        }

        return Ok(languages.ToResponses());
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(
        [FromQuery, Required, MinLength(1), MaxLength(MaxLanguagesPerRequest)] Guid[] ids,
        CancellationToken cancellationToken)
    {
        DeleteLanguagesResult result = await languageService.DeleteAsync([.. ids.Distinct()], cancellationToken);

        if (result.MissingIds.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Languages not found: {string.Join(", ", result.MissingIds)}");
        }

        if (result.DefaultCode is not null)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: $"{result.DefaultCode} is the default language. Make another language the default first.");
        }

        if (result.CodesInTranslations.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: "Languages are used in product or meeting point translations: "
                    + string.Join(", ", result.CodesInTranslations));
        }

        return NoContent();
    }

    [HttpPut(LanguageRoutes.Order)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Move(
        MoveRequest request,
        CancellationToken cancellationToken)
    {
        if (!await languageService.MoveAsync(request.Id, request.TargetId, cancellationToken))
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: "The moved row is no longer in this list. Reload the list and try again.");
        }

        return NoContent();
    }
}
