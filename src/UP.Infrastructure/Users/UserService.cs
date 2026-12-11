using System.Linq.Expressions;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using UP.Application.Auth;
using UP.Application.Images;
using UP.Application.Users;
using UP.Domain.Images;
using UP.Domain.Users;
using UP.Infrastructure.Auth;
using UP.Infrastructure.Email;
using UP.Infrastructure.Identity;

namespace UP.Infrastructure.Users;

internal sealed class UserService(
    UserManager<ApplicationUser> userManager,
    EmailSender emailSender,
    IImageService imageService,
    IRefreshTokenService refreshTokenService,
    IOptions<AdminPanelOptions> adminPanelOptions,
    TimeProvider timeProvider,
    ILogger<UserService> logger) : IUserService
{
    private const string LikeEscape = @"\";

    private static readonly Expression<Func<ApplicationUser, UserAccount>> ToAccount = user => new UserAccount(
        user.Id,
        user.FirstName,
        user.LastName,
        user.Email,
        user.IsDeactivated ? UserStatus.Inactive : user.PasswordHash == null ? UserStatus.Pending : UserStatus.Active,
        user.CreatedAt);

    private static readonly Func<ApplicationUser, UserAccount> MapToAccount = ToAccount.Compile();

    public async Task<SaveUserResult> CreateAsync(string firstName, string lastName, string email)
    {
        DateTimeOffset now = timeProvider.GetUtcNow();
        var user = new ApplicationUser
        {
            Id = Guid.CreateVersion7(now),
            FirstName = firstName,
            LastName = lastName,
            UserName = email,
            Email = email,
            CreatedAt = now,
        };

        IdentityResult result = await userManager.CreateAsync(user);
        if (!result.Succeeded)
        {
            return Failure(result);
        }

        logger.LogUserCreated(user.Id);
        return new SaveUserResult(MapToAccount(user), false, []);
    }

    public async Task<SaveUserResult?> UpdateAsync(Guid id, string firstName, string lastName, string email)
    {
        ApplicationUser? user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return null;
        }

        user.FirstName = firstName;
        user.LastName = lastName;
        user.UserName = email;
        user.Email = email;

        IdentityResult result = await userManager.UpdateAsync(user);

        return result.Succeeded ? new SaveUserResult(MapToAccount(user), false, []) : Failure(result);
    }

    public async Task<UserAccount?> UpdateStatusAsync(Guid id, bool isActive, CancellationToken cancellationToken)
    {
        await userManager.Users
            .Where(user => user.Id == id)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(user => user.IsDeactivated, !isActive),
                cancellationToken);

        if (!isActive)
        {
            await refreshTokenService.RevokeUserTokensAsync(id, CancellationToken.None);
        }

        return await GetAsync(id, cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> DeleteAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken)
    {
        IQueryable<ApplicationUser> users = userManager.Users.Where(user => ids.Contains(user.Id));
        List<Guid> existingIds = await users.Select(user => user.Id).ToListAsync(cancellationToken);
        List<Guid> missingIds = [.. ids.Except(existingIds)];

        if (missingIds.Count > 0)
        {
            return missingIds;
        }

        await users.ExecuteDeleteAsync(cancellationToken);
        await imageService.DeleteAllAsync(ImageEntityType.User, ids, cancellationToken);

        foreach (Guid id in ids)
        {
            logger.LogUserDeleted(id);
        }

        return [];
    }

    public Task<UserAccount?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        userManager.Users
            .Where(user => user.Id == id)
            .Select(ToAccount)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<UserAccount?> UpdateNameAsync(
        Guid id,
        string firstName,
        string lastName,
        CancellationToken cancellationToken)
    {
        await userManager.Users
            .Where(user => user.Id == id)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(user => user.FirstName, firstName)
                    .SetProperty(user => user.LastName, lastName),
                cancellationToken);

        return await GetAsync(id, cancellationToken);
    }

    public async Task<UsersPage> GetAllAsync(
        int first,
        int rows,
        string? globalFilter,
        CancellationToken cancellationToken)
    {
        IQueryable<ApplicationUser> matching = userManager.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(globalFilter))
        {
            string pattern = $"%{EscapeLikePattern(globalFilter.Trim())}%";
            matching = matching.Where(user =>
                EF.Functions.ILike(user.FirstName!, pattern, LikeEscape)
                || EF.Functions.ILike(user.LastName!, pattern, LikeEscape)
                || EF.Functions.ILike(user.Email!, pattern, LikeEscape));
        }

        int totalRecords = await matching.CountAsync(cancellationToken);
        List<UserAccount> items = await matching
            .OrderBy(user => user.CreatedAt)
            .ThenBy(user => user.Id)
            .Skip(first)
            .Take(rows)
            .Select(ToAccount)
            .ToListAsync(cancellationToken);

        return new UsersPage(items, totalRecords);
    }

    public async Task<SendPasswordEmailResult> SendPasswordEmailAsync(Guid userId, CancellationToken cancellationToken)
    {
        ApplicationUser? user = await userManager.FindByIdAsync(userId.ToString());
        if (user?.Email is null)
        {
            return SendPasswordEmailResult.UserNotFound;
        }

        if (user.IsDeactivated)
        {
            return SendPasswordEmailResult.UserInactive;
        }

        if (!emailSender.IsConfigured)
        {
            return SendPasswordEmailResult.EmailNotConfigured;
        }

        (string subject, string introduction) = user.PasswordHash is null
            ? ("Your invitation to UP", "You have been invited to UP. Open this link to choose your password:")
            : ("Change your UP password", "Open this link to choose a new password, or ignore this email to keep your current one:");
        string text = $"""
            Hello {user.FirstName ?? "there"},

            {introduction}

            {await CreatePasswordLinkAsync(user)}

            The link works once and expires in 1 day.
            """;
        bool isSent = await emailSender.SendAsync(user.Email, subject, text, cancellationToken);

        return isSent ? SendPasswordEmailResult.Sent : SendPasswordEmailResult.NotSent;
    }

    private async Task<string> CreatePasswordLinkAsync(ApplicationUser user)
    {
        string token = await userManager.GeneratePasswordResetTokenAsync(user);
        logger.LogPasswordLinkCreated(user.Id);
        string baseUrl = adminPanelOptions.Value.BaseUrl.TrimEnd('/');
        return $"{baseUrl}/set-password?userId={user.Id}&token={Uri.EscapeDataString(token)}";
    }

    private static SaveUserResult Failure(IdentityResult result) =>
        new(null, result.Errors.Any(IsDuplicate), [.. result.Errors.Select(error => error.Description)]);

    private static bool IsDuplicate(IdentityError error) =>
        error.Code is nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName);

    private static string EscapeLikePattern(string text) =>
        text.Replace(LikeEscape, LikeEscape + LikeEscape, StringComparison.Ordinal)
            .Replace("%", LikeEscape + "%", StringComparison.Ordinal)
            .Replace("_", LikeEscape + "_", StringComparison.Ordinal);
}
