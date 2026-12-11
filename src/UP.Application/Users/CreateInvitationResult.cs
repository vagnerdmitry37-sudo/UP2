namespace UP.Application.Users;

public sealed record CreateInvitationResult(bool UserExists, string? Token);
