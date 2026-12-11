namespace UP.Api.Users;

internal static class PhotoUpload
{
    public const long MaxRequestBytes = 11 * 1024 * 1024;

    public const string InvalidPhotoMessage = "The photo is not a valid JPEG, PNG or WebP image.";
}
