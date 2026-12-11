namespace UP.Application.Users;

public sealed record UserAccount(
    Guid Id,
    string? FirstName,
    string? LastName,
    string? Email,
    bool IsPending,
    DateTimeOffset CreatedAt);
