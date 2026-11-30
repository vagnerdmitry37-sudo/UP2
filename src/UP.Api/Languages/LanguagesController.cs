using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<IReadOnlyList<LanguageResponse>>> Update(
        [MinLength(1), MaxLength(MaxLanguagesPerRequest)] IReadOnlyList<UpdateLanguageRequest> requests,
        CancellationToken cancellationToken)
    {
        if (requests.DistinctBy(request => request.Id).Count() != requests.Count)
        {
            ModelState.AddModelError(string.Empty, "Each language can appear only once.");
            return ValidationProblem(ModelState);
        }

        if (requests.DistinctBy(request => request.Code).Count() != requests.Count)
        {
            ModelState.AddModelError(string.Empty, "Each code can appear only once.");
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

        if (result.TakenCodes.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: $"Codes already used by other languages: {string.Join(", ", result.TakenCodes)}");
        }

        return Ok(result.Updated.ToResponses());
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
    public async Task<IActionResult> Delete(
        [FromQuery, Required, MinLength(1), MaxLength(MaxLanguagesPerRequest)] Guid[] ids,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<Guid> missingIds = await languageService.DeleteAsync([.. ids.Distinct()], cancellationToken);

        if (missingIds.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Languages not found: {string.Join(", ", missingIds)}");
        }

        return NoContent();
    }
}
