using UP.Domain.Users;

namespace UP.Api.Users;

public sealed record UserResponse(
    Guid Id,
    string? FirstName,
    string? LastName,
    string? Email,
    UserStatus Status,
    DateTimeOffset CreatedAt);
