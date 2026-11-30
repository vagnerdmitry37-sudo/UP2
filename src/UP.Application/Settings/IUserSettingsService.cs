using UP.Domain.Settings;

namespace UP.Application.Settings;

public interface IUserSettingsService
{
    Task<UserSettings> GetAsync(Guid userId, CancellationToken cancellationToken);

    Task<UserSettings> CreateOrUpdateAsync(UserSettings settings, CancellationToken cancellationToken);
}
