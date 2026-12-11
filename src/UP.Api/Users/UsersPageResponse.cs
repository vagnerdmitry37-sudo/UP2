namespace UP.Api.Users;

public sealed record UsersPageResponse(IReadOnlyList<UserResponse> Items, int TotalRecords);
