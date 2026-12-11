using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

using UP.Application.Auth;
using UP.Infrastructure.Identity;
using UP.Infrastructure.Persistence;

namespace UP.Infrastructure.Auth;

internal sealed class AuthService(
    AppDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    IAccessTokenGenerator accessTokenGenerator,
    IRefreshTokenService refreshTokenService,
    RefreshTokenFactory refreshTokenFactory,
    TimeProvider timeProvider,
    ILogger<AuthService> logger) : IAuthService
{
    private const string InvalidLink = "This link is invalid or has expired.";

    private static readonly string DummyPasswordHash =
        new PasswordHasher<ApplicationUser>().HashPassword(new ApplicationUser(), "dummy-password-for-timing");

    public async Task<IReadOnlyList<string>> SetPasswordAsync(Guid userId, string token, string password)
    {
        ApplicationUser? user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return [InvalidLink];
        }

        IdentityResult result = await userManager.ResetPasswordAsync(user, token, password);
        if (!result.Succeeded)
        {
            return
            [
                .. result.Errors.Select(error =>
                    error.Code == nameof(IdentityErrorDescriber.InvalidToken) ? InvalidLink : error.Description),
            ];
        }

        await refreshTokenService.RevokeUserTokensAsync(user.Id, CancellationToken.None);
        logger.LogPasswordSet(user.Id);
        return [];
    }

    public async Task<AuthTokens?> LoginAsync(string email, string password, CancellationToken cancellationToken)
    {
        ApplicationUser? user = await userManager.FindByEmailAsync(email);
        if (user?.PasswordHash is null || user.IsDeactivated)
        {
            VerifyDummyPassword(password);
            logger.LogLoginWithoutAccount();
            return null;
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            VerifyDummyPassword(password);
            logger.LogLoginLockedOut(user.Id);
            return null;
        }

        bool isPasswordValid = await userManager.CheckPasswordAsync(user, password);

        if (!isPasswordValid)
        {
            await userManager.AccessFailedAsync(user);

            if (await userManager.IsLockedOutAsync(user))
            {
                logger.LogUserLockedOut(user.Id);
            }
            else
            {
                logger.LogLoginInvalidPassword(user.Id);
            }

            return null;
        }

        await userManager.ResetAccessFailedCountAsync(user);

        DateTimeOffset now = timeProvider.GetUtcNow();
        (RefreshToken refreshToken, IssuedRefreshToken issued) = refreshTokenFactory.Create(user.Id, familyId: Guid.CreateVersion7(now));

        dbContext.RefreshTokens.Add(refreshToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        IList<string> roles = await userManager.GetRolesAsync(user);
        AccessToken accessToken = accessTokenGenerator.Generate(
            user.Id,
            user.Email ?? string.Empty,
            user.FirstName,
            user.LastName,
            [.. roles]);

        logger.LogUserLoggedIn(user.Id);
        return new AuthTokens(accessToken, issued);
    }

    private void VerifyDummyPassword(string password) =>
        userManager.PasswordHasher.VerifyHashedPassword(new ApplicationUser(), DummyPasswordHash, password);
}
