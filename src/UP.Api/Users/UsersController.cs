using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using UP.Application.Auth;
using UP.Application.Users;

namespace UP.Api.Users;

[ApiController]
[Route(UserRoutes.Base)]
[Authorize(Roles = Roles.Admin)]
public sealed class UsersController(IUserService userService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<UserResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserResponse>> Create(CreateUserRequest request)
    {
        CreateUserResult result = await userService.CreateAsync(request.FirstName, request.LastName, request.Email);

        if (result.IsEmailTaken)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: $"Email already used by another user: {request.Email}");
        }

        if (result.User is null)
        {
            foreach (string error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return ValidationProblem(ModelState);
        }

        return StatusCode(StatusCodes.Status201Created, result.User.ToResponse());
    }

    [HttpGet]
    [ProducesResponseType<UsersPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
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

    [HttpPost(UserRoutes.Invitations)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType<InvitationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InvitationResponse>> CreateInvitation(Guid id)
    {
        CreateInvitationResult result = await userService.CreateInvitationAsync(id);

        if (!result.UserExists)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: $"User not found: {id}");
        }

        if (result.Token is null)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: "This user has already accepted an invitation.");
        }

        return Ok(new InvitationResponse(result.Token));
    }
}
