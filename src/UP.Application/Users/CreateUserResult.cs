namespace UP.Application.Users;

public sealed record CreateUserResult(UserAccount? User, bool IsEmailTaken, IReadOnlyList<string> Errors);
