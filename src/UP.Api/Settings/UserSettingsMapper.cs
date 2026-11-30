using Riok.Mapperly.Abstractions;

using UP.Domain.Settings;

namespace UP.Api.Settings;

[Mapper]
internal static partial class UserSettingsMapper
{
    [MapperIgnoreTarget(nameof(UserSettings.UserId))]
    public static partial UserSettings ToUserSettings(this UpdateUserSettingsRequest request);

    [MapperIgnoreSource(nameof(UserSettings.UserId))]
    public static partial UserSettingsResponse ToResponse(this UserSettings settings);
}
