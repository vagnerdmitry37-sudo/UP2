namespace UP.Application.Users;

public interface IUserPhotoService
{
    Task<string?> GetUrlAsync(Guid userId, CancellationToken cancellationToken);

    Task<string?> CreateOrReplaceAsync(Guid userId, Stream photo, CancellationToken cancellationToken);
}
