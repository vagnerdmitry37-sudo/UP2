using UP.Domain.ContentLanguages;

namespace UP.Application.ContentLanguages;

public interface IContentLanguageService
{
    Task<CreateContentLanguagesResult> CreateAsync(IReadOnlyList<ContentLanguage> languages, CancellationToken cancellationToken);

    Task<UpdateContentLanguagesResult> UpdateAsync(IReadOnlyList<ContentLanguage> languages, CancellationToken cancellationToken);

    Task<UpdateDefaultContentLanguageResult> UpdateDefaultLanguageAsync(Guid id, CancellationToken cancellationToken);

    Task<DeleteContentLanguagesResult> DeleteAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken);

    Task<ContentLanguagesPage> GetAllAsync(int first, int rows, string? globalFilter, CancellationToken cancellationToken);

    Task<IReadOnlyList<ContentLanguage>> GetByIdsAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken);

    Task<bool> MoveAsync(Guid id, Guid targetId, CancellationToken cancellationToken);
}
