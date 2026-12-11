namespace UP.Api.Users;

internal static class UserRoutes
{
    public const string Base = "api/users";

    public const string ById = "{id:guid}";

    public const string Status = "{id:guid}/status";

    public const string Photo = "{id:guid}/photo";

    public const string PasswordEmails = "{id:guid}/password-emails";
}
