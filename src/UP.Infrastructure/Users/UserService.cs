using System.Linq.Expressions;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using UP.Application.Users;
using UP.Infrastructure.Auth;
using UP.Infrastructure.Identity;

namespace UP.Infrastructure.Users;

internal sealed class UserService(
    UserManager<ApplicationUser> userManager,
    TimeProvider timeProvider,
    ILogger<UserService> logger) : IUserService
{
    private const string LikeEscape = @"\";

    private static readonly Expression<Func<ApplicationUser, UserAccount>> ToAccount = user => new UserAccount(
        user.Id,
        user.FirstName,
        user.LastName,
        user.Email,
        user.PasswordHash == null,
        user.CreatedAt);

    private static readonly Func<ApplicationUser, UserAccount> MapToAccount = ToAccount.Compile();

    public async Task<CreateUserResult> CreateAsync(string firstName, string lastName, string email)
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
            return new CreateUserResult(
                null,
                result.Errors.Any(IsDuplicate),
                [.. result.Errors.Select(error => error.Description)]);
        }

        logger.LogUserCreated(user.Id);
        return new CreateUserResult(MapToAccount(user), false, []);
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

    public async Task<CreateInvitationResult> CreateInvitationAsync(Guid userId)
    {
        ApplicationUser? user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return new CreateInvitationResult(false, null);
        }

        if (user.PasswordHash is not null)
        {
            return new CreateInvitationResult(true, null);
        }

        string token = await userManager.GeneratePasswordResetTokenAsync(user);
        logger.LogInvitationCreated(user.Id);
        return new CreateInvitationResult(true, token);
    }

    private static bool IsDuplicate(IdentityError error) =>
        error.Code is nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName);

    private static string EscapeLikePattern(string text) =>
        text.Replace(LikeEscape, LikeEscape + LikeEscape, StringComparison.Ordinal)
            .Replace("%", LikeEscape + "%", StringComparison.Ordinal)
            .Replace("_", LikeEscape + "_", StringComparison.Ordinal);
}
