namespace UP.Application.Users;

public sealed record UsersPage(IReadOnlyList<UserAccount> Items, int TotalRecords);
