using System.ComponentModel.DataAnnotations;

namespace UP.Api.Auth;

public sealed record AcceptInvitationRequest(
    Guid UserId,
    [Required, MaxLength(1024)] string Token,
    [Required, MaxLength(128)] string Password);
