namespace UP.Infrastructure.Email;

public sealed class EmailOptions
{
    public const string SectionName = "Options:Email";

    public string Host { get; init; } = string.Empty;

    public int Port { get; init; } = 587;

    public string Username { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;

    public string FromAddress { get; init; } = string.Empty;

    public string FromName { get; init; } = string.Empty;

    internal bool IsConfigured => !string.IsNullOrWhiteSpace(Host);
}
