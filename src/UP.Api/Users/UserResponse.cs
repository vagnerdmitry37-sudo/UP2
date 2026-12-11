namespace UP.Api.Users;

public sealed record UserResponse(
    Guid Id,
    string? FirstName,
    string? LastName,
    string? Email,
    bool IsPending,
    DateTimeOffset CreatedAt);
