using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using UP.Api.Auth;
using UP.Application.Users;

namespace UP.Api.Users;

[ApiController]
[Route(UserRoutes.Base)]
[Authorize]
public sealed class UsersController(IUserService userService, IUserPhotoService userPhotoService)
    : ControllerBase
{
    private const int MaxUsersPerRequest = 100;

    [HttpPost]
    [ProducesResponseType<UserDetailsResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDetailsResponse>> Create(CreateUserRequest request)
    {
        SaveUserResult result = await userService.CreateAsync(request.FirstName, request.LastName, request.Email);

        return result.User is null
            ? SaveFailed(result, request.Email)
            : StatusCode(StatusCodes.Status201Created, result.User.ToDetailsResponse(photoUrl: null));
    }

    [HttpPut(UserRoutes.ById)]
    [ProducesResponseType<UserDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDetailsResponse>> Update(
        Guid id,
        UpdateUserRequest request,
        CancellationToken cancellationToken)
    {
        SaveUserResult? result = await userService.UpdateAsync(
            id,
            request.FirstName,
            request.LastName,
            request.Email);

        if (result is null)
        {
            return UserNotFound(id);
        }

        return result.User is null
            ? SaveFailed(result, request.Email)
            : Ok(await ToDetailsAsync(result.User, cancellationToken));
    }

    [HttpPut(UserRoutes.Status)]
    [ProducesResponseType<UserDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDetailsResponse>> UpdateStatus(
        Guid id,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out Guid currentUserId))
        {
            return Unauthorized();
        }

        if (id == currentUserId && !request.IsActive)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: "You can't deactivate your own account.");
        }

        UserAccount? user = await userService.UpdateStatusAsync(id, request.IsActive, cancellationToken);

        return user is null ? UserNotFound(id) : Ok(await ToDetailsAsync(user, cancellationToken));
    }

    [HttpPut(UserRoutes.Photo)]
    [RequestSizeLimit(PhotoUpload.MaxRequestBytes)]
    [ProducesResponseType<UserDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDetailsResponse>> UpdatePhoto(
        Guid id,
        IFormFile photo,
        CancellationToken cancellationToken)
    {
        UserAccount? user = await userService.GetAsync(id, cancellationToken);

        if (user is null)
        {
            return UserNotFound(id);
        }

        await using Stream content = photo.OpenReadStream();
        string? photoUrl = await userPhotoService.CreateOrReplaceAsync(id, content, cancellationToken);

        if (photoUrl is null)
        {
            ModelState.AddModelError(nameof(photo), PhotoUpload.InvalidPhotoMessage);
            return ValidationProblem(ModelState);
        }

        return Ok(user.ToDetailsResponse(photoUrl));
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(
        [FromQuery, Required, MinLength(1), MaxLength(MaxUsersPerRequest)] Guid[] ids,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out Guid currentUserId))
        {
            return Unauthorized();
        }

        if (ids.Contains(currentUserId))
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: "You can't delete your own account.");
        }

        IReadOnlyList<Guid> missingIds = await userService.DeleteAsync([.. ids.Distinct()], cancellationToken);

        if (missingIds.Count > 0)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Users not found: {string.Join(", ", missingIds)}");
        }

        return NoContent();
    }

    [HttpGet]
    [ProducesResponseType<UsersPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UsersPageResponse>> GetAll(
        [FromQuery] GetUsersRequest request,
        CancellationToken cancellationToken)
    {
        UsersPage page = await userService.GetAllAsync(
            request.First,
            request.Rows,
            request.GlobalFilter,
            cancellationToken);

        return Ok(page.ToResponse());
    }

    [HttpGet(UserRoutes.ById)]
    [ProducesResponseType<UserDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDetailsResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        UserAccount? user = await userService.GetAsync(id, cancellationToken);

        return user is null ? UserNotFound(id) : Ok(await ToDetailsAsync(user, cancellationToken));
    }

    [HttpPost(UserRoutes.PasswordEmails)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> SendPasswordEmail(Guid id, CancellationToken cancellationToken) =>
        await userService.SendPasswordEmailAsync(id, cancellationToken) switch
        {
            SendPasswordEmailResult.Sent => NoContent(),
            SendPasswordEmailResult.UserNotFound => UserNotFound(id),
            SendPasswordEmailResult.UserInactive => Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: "The user is inactive."),
            SendPasswordEmailResult.EmailNotConfigured => EmailFailed("Email is not set up on the server."),
            _ => EmailFailed("The email could not be sent. Please try again."),
        };

    private async Task<UserDetailsResponse> ToDetailsAsync(UserAccount user, CancellationToken cancellationToken) =>
        user.ToDetailsResponse(await userPhotoService.GetUrlAsync(user.Id, cancellationToken));

    private ObjectResult EmailFailed(string detail) =>
        Problem(statusCode: StatusCodes.Status502BadGateway, detail: detail);

    private ObjectResult UserNotFound(Guid id) =>
        Problem(statusCode: StatusCodes.Status404NotFound, detail: $"User not found: {id}");

    private ActionResult SaveFailed(SaveUserResult result, string email)
    {
        if (result.IsEmailTaken)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: $"Email already used by another user: {email}");
        }

        foreach (string error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error);
        }

        return ValidationProblem(ModelState);
    }
}
