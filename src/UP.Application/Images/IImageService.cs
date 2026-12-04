using UP.Domain.Images;

namespace UP.Application.Images;

public interface IImageService
{
    Task<CreateImagesResult> CreateAsync(
        ImageEntityType entityType,
        Guid entityId,
        IReadOnlyList<ImageFile> files,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<PublicImage>> GetAllAsync(
        ImageEntityType entityType,
        IReadOnlyList<Guid> entityIds,
        CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, string>> GetCoverThumbnailUrlsAsync(
        ImageEntityType entityType,
        IReadOnlyList<Guid> entityIds,
        CancellationToken cancellationToken);

    Task CreateThumbnailsAsync(CancellationToken cancellationToken);

    Task<UpdateImageOrderResult> UpdateOrderAsync(
        ImageEntityType entityType,
        Guid entityId,
        IReadOnlyList<Guid> imageIds,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Guid>> DeleteAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken);

    Task DeleteAllAsync(
        ImageEntityType entityType,
        IReadOnlyList<Guid> entityIds,
        CancellationToken cancellationToken);
}
