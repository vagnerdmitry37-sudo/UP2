using UP.Domain.Languages;

namespace UP.Application.Languages;

public interface ILanguageService
{
    Task<CreateLanguagesResult> CreateAsync(IReadOnlyList<Language> languages, CancellationToken cancellationToken);

    Task<UpdateLanguagesResult> UpdateAsync(IReadOnlyList<Language> languages, CancellationToken cancellationToken);

    Task<UpdateDefaultLanguageResult> UpdateDefaultLanguageAsync(Guid id, CancellationToken cancellationToken);

    Task<DeleteLanguagesResult> DeleteAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken);

    Task<LanguagesPage> GetAllAsync(int first, int rows, string? globalFilter, CancellationToken cancellationToken);

    Task<IReadOnlyList<Language>> GetByIdsAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken);

    Task<bool> MoveAsync(Guid id, Guid targetId, CancellationToken cancellationToken);
}
