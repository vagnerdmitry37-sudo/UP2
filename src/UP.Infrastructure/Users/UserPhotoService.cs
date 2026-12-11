using UP.Application.Images;
using UP.Application.Users;
using UP.Domain.Images;

namespace UP.Infrastructure.Users;

internal sealed class UserPhotoService(IImageService imageService) : IUserPhotoService
{
    private const string FileName = "photo";

    public async Task<string?> GetUrlAsync(Guid userId, CancellationToken cancellationToken)
    {
        IReadOnlyList<PublicImage> photos = await GetPhotosAsync(userId, cancellationToken);

        return photos.Count > 0 ? photos[^1].Url : null;
    }

    public async Task<string?> CreateOrReplaceAsync(Guid userId, Stream photo, CancellationToken cancellationToken)
    {
        IReadOnlyList<PublicImage> previousPhotos = await GetPhotosAsync(userId, cancellationToken);
        CreateImagesResult result = await imageService.CreateAsync(
            ImageEntityType.User,
            userId,
            [new ImageFile(FileName, photo)],
            cancellationToken);

        if (result.Created.Count == 0)
        {
            return null;
        }

        if (previousPhotos.Count > 0)
        {
            await imageService.DeleteAsync([.. previousPhotos.Select(previous => previous.Id)], cancellationToken);
        }

        return result.Created[0].Url;
    }

    private Task<IReadOnlyList<PublicImage>> GetPhotosAsync(Guid userId, CancellationToken cancellationToken) =>
        imageService.GetAllAsync(ImageEntityType.User, [userId], cancellationToken);
}
