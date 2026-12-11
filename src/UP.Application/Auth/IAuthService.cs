namespace UP.Application.Auth;

public interface IAuthService
{
    Task<IReadOnlyList<string>> AcceptInvitationAsync(Guid userId, string token, string password);

    Task<AuthTokens?> LoginAsync(string email, string password, CancellationToken cancellationToken);
}
