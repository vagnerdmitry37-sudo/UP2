namespace UP.Application.Auth;

public interface IAccessTokenGenerator
{
    AccessToken Generate(
        Guid userId,
        string email,
        string? firstName,
        string? lastName,
        IReadOnlyCollection<string> roles);
}

public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);
