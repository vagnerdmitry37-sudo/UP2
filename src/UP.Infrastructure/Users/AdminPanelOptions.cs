namespace UP.Infrastructure.Users;

public sealed class AdminPanelOptions
{
    public const string SectionName = "Options:AdminPanel";

    public string BaseUrl { get; init; } = string.Empty;
}
