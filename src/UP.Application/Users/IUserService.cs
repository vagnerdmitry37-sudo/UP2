namespace UP.Application.Users;

public interface IUserService
{
    Task<CreateUserResult> CreateAsync(string firstName, string lastName, string email);

    Task<UsersPage> GetAllAsync(int first, int rows, string? globalFilter, CancellationToken cancellationToken);

    Task<CreateInvitationResult> CreateInvitationAsync(Guid userId);
}
