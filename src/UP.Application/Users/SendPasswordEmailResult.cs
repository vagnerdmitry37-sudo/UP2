namespace UP.Application.Users;

public enum SendPasswordEmailResult
{
    Sent,
    UserNotFound,
    UserInactive,
    EmailNotConfigured,
    NotSent,
}
