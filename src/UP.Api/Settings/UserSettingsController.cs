using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using UP.Api.Auth;
using UP.Application.Settings;
using UP.Domain.Settings;

namespace UP.Api.Settings;

[ApiController]
[Route(UserSettingsRoutes.Base)]
[Authorize]
public sealed class UserSettingsController(IUserSettingsService userSettingsService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<UserSettingsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserSettingsResponse>> Get(CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out Guid userId))
        {
            return Unauthorized();
        }

        UserSettings settings = await userSettingsService.GetAsync(userId, cancellationToken);

        return Ok(settings.ToResponse());
    }

    [HttpPut]
    [ProducesResponseType<UserSettingsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserSettingsResponse>> Update(
        UpdateUserSettingsRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out Guid userId))
        {
            return Unauthorized();
        }

        UserSettings settings = request.ToUserSettings();
        settings.UserId = userId;

        UserSettings savedSettings = await userSettingsService.CreateOrUpdateAsync(settings, cancellationToken);

        return Ok(savedSettings.ToResponse());
    }
}
