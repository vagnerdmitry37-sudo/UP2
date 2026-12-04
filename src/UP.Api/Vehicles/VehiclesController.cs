using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using UP.Api.Ordering;
using UP.Application.Vehicles;

namespace UP.Api.Vehicles;

[ApiController]
[Route(VehicleRoutes.Base)]
[Authorize]
public sealed class VehiclesController(IVehicleService vehicleService) : ControllerBase
{
    private const int MaxVehiclesPerRequest = 100;
    private const string TranslationsKey = "Translations";

    [HttpPost]
    [ProducesResponseType<IReadOnlyList<VehicleDetailsResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<VehicleDetailsResponse>>> Create(
        [MinLength(1), MaxLength(MaxVehiclesPerRequest)] IReadOnlyList<CreateVehicleRequest> requests,
        CancellationToken cancellationToken)
    {
        CreateVehiclesResult result = await vehicleService.CreateAsync(
            [.. requests.Select(request => request.ToVehicle())],
            cancellationToken);

        if (result.TranslationsError is { } translationsError)
        {
            return TranslationsProblem(translationsError);
        }

        IReadOnlyList<VehicleDetails> created = await vehicleService.GetByIdsAsync(
            [.. result.Created.Select(vehicle => vehicle.Id)],
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, created.ToResponses());
    }

    [HttpGet]
    [ProducesResponseType<VehiclesPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<VehiclesPageResponse>> GetAll(
        [FromQuery] GetVehiclesRequest request,
        CancellationToken cancellationToken)
    {
        VehiclesPage page = await vehicleService.GetAllAsync(
            request.First,
            request.Rows,
            request.GlobalFilter,
            cancellationToken);

        return Ok(page.ToResponse());
    }

    [HttpGet(VehicleRoutes.ByIds)]
    [ProducesResponseType<IReadOnlyList<VehicleDetailsResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<VehicleDetailsResponse>>> GetByIds(
        [FromQuery, Required, MinLength(1), MaxLength(MaxVehiclesPerRequest)] Guid[] ids,
        CancellationToken cancellationToken)
    {
        Guid[] requestedIds = [.. ids.Distinct()];
        IReadOnlyList<VehicleDetails> vehicles =
            await vehicleService.GetByIdsAsync(requestedIds, cancellationToken);

        if (vehicles.Count != requestedIds.Length)
        {
            IEnumerable<Guid> missingIds =
                requestedIds.Except(vehicles.Select(details => details.Vehicle.Id));
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Vehicles not found: {string.Join(", ", missingIds)}");
        }

        return Ok(vehicles.ToResponses());
    }

    [HttpPut]
    [ProducesResponseType<IReadOnlyList<VehicleDetailsResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<VehicleDetailsResponse>>> Update(
        [MinLength(1), MaxLength(MaxVehiclesPerRequest)] IReadOnlyList<UpdateVehicleRequest> requests,
        CancellationToken cancellationToken)
    {
        if (requests.DistinctBy(request => request.Id).Count() != requests.Count)
        {
            ModelState.AddModelError(string.Empty, "Each vehicle can appear only once.");
            return ValidationProblem(ModelState);
        }

        UpdateVehiclesResult result = await vehicleService.UpdateAsync(
            [.. requests.Select(request => request.ToVehicle())],
            cancellationToken);

        if (result.MissingIds.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Vehicles not found: {string.Join(", ", result.MissingIds)}");
        }

        if (result.TranslationsError is { } translationsError)
        {
            return TranslationsProblem(translationsError);
        }

        IReadOnlyList<VehicleDetails> updated = await vehicleService.GetByIdsAsync(
            [.. result.Updated.Select(vehicle => vehicle.Id)],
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
        [FromQuery, Required, MinLength(1), MaxLength(MaxVehiclesPerRequest)] Guid[] ids,
        CancellationToken cancellationToken)
    {
        DeleteVehiclesResult result = await vehicleService.DeleteAsync([.. ids.Distinct()], cancellationToken);

        if (result.MissingIds.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Vehicles not found: {string.Join(", ", result.MissingIds)}");
        }

        if (result.IdsInProducts.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: $"Vehicles are used by products: {string.Join(", ", result.IdsInProducts)}");
        }

        return NoContent();
    }

    private ActionResult TranslationsProblem(VehicleTranslationsError error)
    {
        string message = error switch
        {
            { UnknownLanguageCodes.Count: > 0 } =>
                $"Languages not found: {string.Join(", ", error.UnknownLanguageCodes)}",
            { DefaultLanguageCode: null } => "Add a default language before creating vehicles.",
            _ => $"Enter a name in {string.Join(", ", error.IncompleteLanguageCodes)}. "
                + $"The default language ({error.DefaultLanguageCode}) always needs one.",
        };

        ModelState.AddModelError(TranslationsKey, message);
        return ValidationProblem(ModelState);
    }

    [HttpPut(VehicleRoutes.Order)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Move(
        MoveRequest request,
        CancellationToken cancellationToken)
    {
        if (!await vehicleService.MoveAsync(request.Id, request.TargetId, cancellationToken))
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: "The moved row is no longer in this list. Reload the list and try again.");
        }

        return NoContent();
    }
}
