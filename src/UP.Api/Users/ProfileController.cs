using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using UP.Api.Auth;
using UP.Application.Users;

namespace UP.Api.Users;

[ApiController]
[Route(ProfileRoutes.Base)]
[Authorize]
public sealed class ProfileController(IUserService userService, IUserPhotoService userPhotoService)
    : ControllerBase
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

        return user is null ? Unauthorized() : Ok(await ToResponseAsync(user, cancellationToken));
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

        return user is null ? Unauthorized() : Ok(await ToResponseAsync(user, cancellationToken));
    }

    [HttpPut(ProfileRoutes.Photo)]
    [RequestSizeLimit(PhotoUpload.MaxRequestBytes)]
    [ProducesResponseType<ProfileResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ProfileResponse>> UpdatePhoto(IFormFile photo, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out Guid userId)
            || await userService.GetAsync(userId, cancellationToken) is not { } user)
        {
            return Unauthorized();
        }

        await using Stream content = photo.OpenReadStream();
        string? photoUrl = await userPhotoService.CreateOrReplaceAsync(userId, content, cancellationToken);

        if (photoUrl is null)
        {
            ModelState.AddModelError(nameof(photo), PhotoUpload.InvalidPhotoMessage);
            return ValidationProblem(ModelState);
        }

        return Ok(user.ToProfileResponse(photoUrl));
    }

    private async Task<ProfileResponse> ToResponseAsync(UserAccount user, CancellationToken cancellationToken) =>
        user.ToProfileResponse(await userPhotoService.GetUrlAsync(user.Id, cancellationToken));
}
