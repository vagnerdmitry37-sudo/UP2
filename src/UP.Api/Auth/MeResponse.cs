namespace UP.Api.Auth;

public sealed record MeResponse(Guid Id, string Email, string? FirstName, string? LastName);
