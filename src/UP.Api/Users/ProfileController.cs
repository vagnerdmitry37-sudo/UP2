using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using UP.Api.Auth;
using UP.Application.Users;

namespace UP.Api.Users;

[ApiController]
[Route(ProfileRoutes.Base)]
[Authorize]
public sealed class ProfileController(IUserService userService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ProfileResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ProfileResponse>> Get(CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out Guid userId))
        {
            return Unauthorized();
        }

        UserAccount? user = await userService.GetAsync(userId, cancellationToken);

        return user is null ? Unauthorized() : Ok(user.ToProfileResponse());
    }

    [HttpPut]
    [ProducesResponseType<ProfileResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ProfileResponse>> Update(
        UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out Guid userId))
        {
            return Unauthorized();
        }

        UserAccount? user = await userService.UpdateNameAsync(
            userId,
            request.FirstName,
            request.LastName,
            cancellationToken);

        return user is null ? Unauthorized() : Ok(user.ToProfileResponse());
    }
}
