namespace UP.Application.Users;

public enum SendPasswordEmailResult
{
    Sent,
    UserNotFound,
    EmailNotConfigured,
    NotSent,
}
