namespace UP.Api.Users;

public sealed record UserDetailsResponse(
    Guid Id,
    string? FirstName,
    string? LastName,
    string? Email,
    bool IsPending,
    DateTimeOffset CreatedAt,
    string? PhotoUrl);
