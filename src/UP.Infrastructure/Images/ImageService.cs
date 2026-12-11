using System.Net;

using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using UP.Application.Images;
using UP.Domain.Images;
using UP.Infrastructure.Persistence;

namespace UP.Infrastructure.Images;

internal sealed class ImageService(
    AppDbContext dbContext,
    IAmazonS3 s3,
    IOptions<R2Options> options,
    ILogger<ImageService> logger) : IImageService
{
    private const string WebpContentType = "image/webp";
    private const string ImmutableCacheControl = "public, max-age=31536000, immutable";

    private readonly R2Options _r2 = options.Value;

    public async Task<CreateImagesResult> CreateAsync(
        ImageEntityType entityType,
        Guid entityId,
        IReadOnlyList<ImageFile> files,
        CancellationToken cancellationToken)
    {
        if (!await EntityExistsAsync(entityType, entityId, cancellationToken))
        {
            return new CreateImagesResult(false, [], []);
        }

        List<(string FileName, EncodedImage Encoded)> encodedFiles = [];
        List<int> invalidFileIndexes = [];

        for (int index = 0; index < files.Count; index++)
        {
            EncodedImage? encoded = ImageEncoder.TryEncodeAsWebp(files[index].Content);

            if (encoded is null)
            {
                invalidFileIndexes.Add(index);
            }
            else
            {
                encodedFiles.Add((files[index].FileName, encoded));
            }
        }

        if (invalidFileIndexes.Count > 0)
        {
            return new CreateImagesResult(true, invalidFileIndexes, []);
        }

        int lastSortOrder = await dbContext.Images
            .Where(image => image.EntityType == entityType && image.EntityId == entityId)
            .MaxAsync(image => (int?)image.SortOrder, cancellationToken) ?? -1;

        List<Image> images = [];

        foreach ((string fileName, EncodedImage encoded) in encodedFiles)
        {
            Guid imageId = Guid.CreateVersion7();
            var image = new Image
            {
                Id = imageId,
                EntityType = entityType,
                EntityId = entityId,
                Key = $"{entityType}/{entityId}/{imageId}.webp",
                FileName = fileName,
                SortOrder = lastSortOrder + images.Count + 1,
            };

            await PutWebpAsync(image.Key, encoded.Webp, cancellationToken);
            await PutWebpAsync(ThumbnailKey(image), encoded.ThumbnailWebp, cancellationToken);

            images.Add(image);
        }

        dbContext.Images.AddRange(images);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new CreateImagesResult(true, [], [.. images.Select(ToPublicImage)]);
    }

    public async Task<IReadOnlyList<PublicImage>> GetAllAsync(
        ImageEntityType entityType,
        IReadOnlyList<Guid> entityIds,
        CancellationToken cancellationToken)
    {
        List<Image> images = await dbContext.Images
            .AsNoTracking()
            .Where(image => image.EntityType == entityType && entityIds.Contains(image.EntityId))
            .OrderBy(image => image.EntityId)
            .ThenBy(image => image.SortOrder)
            .ToListAsync(cancellationToken);

        return [.. images.Select(ToPublicImage)];
    }

    public async Task<IReadOnlyDictionary<Guid, string>> GetCoverThumbnailUrlsAsync(
        ImageEntityType entityType,
        IReadOnlyList<Guid> entityIds,
        CancellationToken cancellationToken)
    {
        List<Image> images = await dbContext.Images
            .AsNoTracking()
            .Where(image => image.EntityType == entityType && entityIds.Contains(image.EntityId))
            .OrderBy(image => image.SortOrder)
            .ToListAsync(cancellationToken);

        return images
            .GroupBy(image => image.EntityId)
            .ToDictionary(group => group.Key, group => PublicUrl(ThumbnailKey(group.First())));
    }

    public async Task CreateThumbnailsAsync(CancellationToken cancellationToken)
    {
        List<Image> images = await dbContext.Images.AsNoTracking().ToListAsync(cancellationToken);

        foreach (Image image in images)
        {
            byte[]? thumbnail = await TryEncodeThumbnailFromStoredImageAsync(image, cancellationToken);

            if (thumbnail is null)
            {
                logger.LogThumbnailNotCreated(image.Id, image.Key);
            }
            else
            {
                await PutWebpAsync(ThumbnailKey(image), thumbnail, cancellationToken);
            }
        }
    }

    public async Task<UpdateImageOrderResult> UpdateOrderAsync(
        ImageEntityType entityType,
        Guid entityId,
        IReadOnlyList<Guid> imageIds,
        CancellationToken cancellationToken)
    {
        List<Image> images = await dbContext.Images
            .Where(image => image.EntityType == entityType && image.EntityId == entityId)
            .ToListAsync(cancellationToken);

        if (images.Count != imageIds.Count || !images.All(image => imageIds.Contains(image.Id)))
        {
            return new UpdateImageOrderResult(false, []);
        }

        for (int position = 0; position < imageIds.Count; position++)
        {
            images.First(image => image.Id == imageIds[position]).SortOrder = position;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return new UpdateImageOrderResult(true, [.. images.OrderBy(image => image.SortOrder).Select(ToPublicImage)]);
    }

    public async Task<IReadOnlyList<Guid>> DeleteAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken)
    {
        List<Image> images = await dbContext.Images
            .Where(image => ids.Contains(image.Id))
            .ToListAsync(cancellationToken);
        List<Guid> missingIds = [.. ids.Except(images.Select(image => image.Id))];

        if (missingIds.Count > 0)
        {
            return missingIds;
        }

        await RemoveWithFilesAsync(images, cancellationToken);

        return [];
    }

    public async Task DeleteAllAsync(
        ImageEntityType entityType,
        IReadOnlyList<Guid> entityIds,
        CancellationToken cancellationToken)
    {
        List<Image> images = await dbContext.Images
            .Where(image => image.EntityType == entityType && entityIds.Contains(image.EntityId))
            .ToListAsync(cancellationToken);

        if (images.Count > 0)
        {
            await RemoveWithFilesAsync(images, cancellationToken);
        }
    }

    private async Task RemoveWithFilesAsync(List<Image> images, CancellationToken cancellationToken)
    {
        dbContext.Images.RemoveRange(images);
        await dbContext.SaveChangesAsync(cancellationToken);

        try
        {
            await s3.DeleteObjectsAsync(
                new DeleteObjectsRequest
                {
                    BucketName = _r2.Bucket,
                    Objects =
                    [
                        .. images.SelectMany(image => new[]
                        {
                            new KeyVersion { Key = image.Key },
                            new KeyVersion { Key = ThumbnailKey(image) },
                        }),
                    ],
                },
                cancellationToken);
        }
        catch (AmazonServiceException exception)
        {
            logger.LogImageFilesNotDeleted(exception, images.Count);
        }
    }

    private Task<bool> EntityExistsAsync(
        ImageEntityType entityType,
        Guid entityId,
        CancellationToken cancellationToken) => entityType switch
        {
            ImageEntityType.Product => dbContext.Products.AnyAsync(product => product.Id == entityId, cancellationToken),
            ImageEntityType.MeetingPoint => dbContext.MeetingPoints.AnyAsync(
                meetingPoint => meetingPoint.Id == entityId,
                cancellationToken),
            ImageEntityType.Vehicle => dbContext.Vehicles.AnyAsync(vehicle => vehicle.Id == entityId, cancellationToken),
            ImageEntityType.User => dbContext.Users.AnyAsync(user => user.Id == entityId, cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(entityType), entityType, "Unknown image entity type."),
        };

    private async Task<byte[]?> TryEncodeThumbnailFromStoredImageAsync(Image image, CancellationToken cancellationToken)
    {
        try
        {
            using GetObjectResponse stored = await s3.GetObjectAsync(_r2.Bucket, image.Key, cancellationToken);
            using var content = new MemoryStream();
            await stored.ResponseStream.CopyToAsync(content, cancellationToken);
            content.Position = 0;

            return ImageEncoder.TryEncodeThumbnailAsWebp(content);
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    private async Task PutWebpAsync(string key, byte[] webp, CancellationToken cancellationToken)
    {
        using var content = new MemoryStream(webp);
        var request = new PutObjectRequest
        {
            BucketName = _r2.Bucket,
            Key = key,
            InputStream = content,
            ContentType = WebpContentType,
            UseChunkEncoding = false,
        };
        request.Headers.CacheControl = ImmutableCacheControl;

        await s3.PutObjectAsync(request, cancellationToken);
    }

    private static string ThumbnailKey(Image image) => $"{image.EntityType}/{image.EntityId}/{image.Id}-thumb.webp";

    private string PublicUrl(string key) => $"{_r2.PublicBaseUrl.TrimEnd('/')}/{key}";

    private PublicImage ToPublicImage(Image image) =>
        new(
            image.Id,
            image.EntityType,
            image.EntityId,
            image.SortOrder,
            image.FileName,
            PublicUrl(image.Key),
            PublicUrl(ThumbnailKey(image)));
}
