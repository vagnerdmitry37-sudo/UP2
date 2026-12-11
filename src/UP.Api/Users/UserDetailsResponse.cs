using UP.Domain.Users;

namespace UP.Api.Users;

public sealed record UserDetailsResponse(
    Guid Id,
    string? FirstName,
    string? LastName,
    string? Email,
    UserStatus Status,
    DateTimeOffset CreatedAt,
    string? PhotoUrl);
