using UP.Domain.Settings;

namespace UP.Api.Settings;

public sealed record UserSettingsResponse(Theme Theme, InterfaceLanguage InterfaceLanguage);
