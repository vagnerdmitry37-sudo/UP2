namespace UP.Domain.Settings;

public sealed class UserSettings
{
    public Guid UserId { get; set; }

    public Theme Theme { get; set; } = Theme.System;

    public InterfaceLanguage InterfaceLanguage { get; set; } = InterfaceLanguage.English;
}
