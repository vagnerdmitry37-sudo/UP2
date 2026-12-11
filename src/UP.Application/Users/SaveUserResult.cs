namespace UP.Application.Users;

public sealed record SaveUserResult(UserAccount? User, bool IsEmailTaken, IReadOnlyList<string> Errors);
