using Microsoft.EntityFrameworkCore;

using UP.Application.Settings;
using UP.Domain.Settings;
using UP.Infrastructure.Persistence;

namespace UP.Infrastructure.Settings;

internal sealed class UserSettingsService(AppDbContext dbContext) : IUserSettingsService
{
    public async Task<UserSettings> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        UserSettings? settings = await dbContext.UserSettings
            .AsNoTracking()
            .SingleOrDefaultAsync(settings => settings.UserId == userId, cancellationToken);

        return settings ?? new UserSettings { UserId = userId };
    }

    public async Task<UserSettings> CreateOrUpdateAsync(UserSettings settings, CancellationToken cancellationToken)
    {
        UserSettings? existingSettings = await dbContext.UserSettings
            .SingleOrDefaultAsync(existing => existing.UserId == settings.UserId, cancellationToken);

        if (existingSettings is null)
        {
            dbContext.UserSettings.Add(settings);
            await dbContext.SaveChangesAsync(cancellationToken);
            return settings;
        }

        existingSettings.Theme = settings.Theme;
        existingSettings.InterfaceLanguage = settings.InterfaceLanguage;
        await dbContext.SaveChangesAsync(cancellationToken);

        return existingSettings;
    }
}
