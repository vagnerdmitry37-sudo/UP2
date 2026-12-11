using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using UP.Api.Ordering;
using UP.Application.Currencies;
using UP.Domain.Currencies;

namespace UP.Api.Currencies;

[ApiController]
[Route(CurrencyRoutes.Base)]
[Authorize]
public sealed class CurrenciesController(ICurrencyService currencyService) : ControllerBase
{
    private const int MaxCurrenciesPerRequest = 100;

    [HttpPost]
    [ProducesResponseType<IReadOnlyList<CurrencyResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<IReadOnlyList<CurrencyResponse>>> Create(
        [MinLength(1), MaxLength(MaxCurrenciesPerRequest)] IReadOnlyList<CreateCurrencyRequest> requests,
        CancellationToken cancellationToken)
    {
        if (requests.DistinctBy(request => request.Code).Count() != requests.Count)
        {
            ModelState.AddModelError(string.Empty, "Each code can appear only once.");
            return ValidationProblem(ModelState);
        }

        CreateCurrenciesResult result = await currencyService.CreateAsync(
            [.. requests.Select(request => request.ToCurrency())],
            cancellationToken);

        if (result.TakenCodes.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: $"Codes already used by other currencies: {string.Join(", ", result.TakenCodes)}");
        }

        return StatusCode(StatusCodes.Status201Created, result.Created.ToResponses());
    }

    [HttpPut]
    [ProducesResponseType<IReadOnlyList<CurrencyResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<IReadOnlyList<CurrencyResponse>>> Update(
        [MinLength(1), MaxLength(MaxCurrenciesPerRequest)] IReadOnlyList<UpdateCurrencyRequest> requests,
        CancellationToken cancellationToken)
    {
        if (requests.DistinctBy(request => request.Id).Count() != requests.Count)
        {
            ModelState.AddModelError(string.Empty, "Each currency can appear only once.");
            return ValidationProblem(ModelState);
        }

        if (requests.DistinctBy(request => request.Code).Count() != requests.Count)
        {
            ModelState.AddModelError(string.Empty, "Each code can appear only once.");
            return ValidationProblem(ModelState);
        }

        UpdateCurrenciesResult result = await currencyService.UpdateAsync(
            [.. requests.Select(request => request.ToCurrency())],
            cancellationToken);

        if (result.MissingIds.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Currencies not found: {string.Join(", ", result.MissingIds)}");
        }

        if (result.TakenCodes.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: $"Codes already used by other currencies: {string.Join(", ", result.TakenCodes)}");
        }

        return Ok(result.Updated.ToResponses());
    }

    [HttpPut(CurrencyRoutes.BaseCurrency)]
    [ProducesResponseType<CurrencyResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CurrencyResponse>> UpdateBaseCurrency(
        UpdateBaseCurrencyRequest request,
        CancellationToken cancellationToken)
    {
        Currency? baseCurrency = await currencyService.UpdateBaseCurrencyAsync(request.CurrencyId, cancellationToken);
        if (baseCurrency is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Currency not found: {request.CurrencyId}");
        }

        return Ok(baseCurrency.ToResponse());
    }

    [HttpGet]
    [ProducesResponseType<CurrenciesPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CurrenciesPageResponse>> GetAll(
        [FromQuery] GetCurrenciesRequest request,
        CancellationToken cancellationToken)
    {
        CurrenciesPage page = await currencyService.GetAllAsync(
            request.First,
            request.Rows,
            request.GlobalFilter,
            cancellationToken);

        return Ok(page.ToResponse());
    }

    [AllowAnonymous]
    [HttpGet(CurrencyRoutes.Public)]
    [ProducesResponseType<IReadOnlyList<PublicCurrencyResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PublicCurrencyResponse>>> GetPublic(CancellationToken cancellationToken)
    {
        CurrenciesPage page = await currencyService.GetAllAsync(0, MaxCurrenciesPerRequest, null, cancellationToken);

        return Ok(page.Items.ToPublicResponses());
    }

    [HttpGet(CurrencyRoutes.ByIds)]
    [ProducesResponseType<IReadOnlyList<CurrencyResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<CurrencyResponse>>> GetByIds(
        [FromQuery, Required, MinLength(1), MaxLength(MaxCurrenciesPerRequest)] Guid[] ids,
        CancellationToken cancellationToken)
    {
        Guid[] requestedIds = [.. ids.Distinct()];
        IReadOnlyList<Currency> currencies = await currencyService.GetByIdsAsync(requestedIds, cancellationToken);

        if (currencies.Count != requestedIds.Length)
        {
            IEnumerable<Guid> missingIds = requestedIds.Except(currencies.Select(currency => currency.Id));
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Currencies not found: {string.Join(", ", missingIds)}");
        }

        return Ok(currencies.ToResponses());
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(
        [FromQuery, Required, MinLength(1), MaxLength(MaxCurrenciesPerRequest)] Guid[] ids,
        CancellationToken cancellationToken)
    {
        DeleteCurrenciesResult result = await currencyService.DeleteAsync([.. ids.Distinct()], cancellationToken);

        if (result.MissingIds.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Currencies not found: {string.Join(", ", result.MissingIds)}");
        }

        if (result.BaseCode is not null)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: $"{result.BaseCode} is the base currency. Make another currency the base first.");
        }

        if (result.CodesInPrices.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: $"Currencies are used in product prices: {string.Join(", ", result.CodesInPrices)}");
        }

        return NoContent();
    }

    [HttpPut(CurrencyRoutes.Order)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Move(
        MoveRequest request,
        CancellationToken cancellationToken)
    {
        if (!await currencyService.MoveAsync(request.Id, request.TargetId, cancellationToken))
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: "The moved row is no longer in this list. Reload the list and try again.");
        }

        return NoContent();
    }
}
