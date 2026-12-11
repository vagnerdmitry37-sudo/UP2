using UP.Domain.Users;

namespace UP.Application.Users;

public sealed record UserAccount(
    Guid Id,
    string? FirstName,
    string? LastName,
    string? Email,
    UserStatus Status,
    DateTimeOffset CreatedAt);
