namespace UP.Application.Users;

public interface IUserService
{
    Task<SaveUserResult> CreateAsync(string firstName, string lastName, string email);

    Task<SaveUserResult?> UpdateAsync(Guid id, string firstName, string lastName, string email);

    Task<UserAccount?> UpdateStatusAsync(Guid id, bool isActive, CancellationToken cancellationToken);

    Task<IReadOnlyList<Guid>> DeleteAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken);

    Task<UserAccount?> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<UserAccount?> UpdateNameAsync(Guid id, string firstName, string lastName, CancellationToken cancellationToken);

    Task<UsersPage> GetAllAsync(int first, int rows, string? globalFilter, CancellationToken cancellationToken);

    Task<SendPasswordEmailResult> SendPasswordEmailAsync(Guid userId, CancellationToken cancellationToken);
}
