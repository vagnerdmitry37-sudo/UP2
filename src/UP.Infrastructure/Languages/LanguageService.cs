using Microsoft.EntityFrameworkCore;

using UP.Application.Languages;
using UP.Domain.Languages;
using UP.Infrastructure.Persistence;

namespace UP.Infrastructure.Languages;

internal sealed class LanguageService(AppDbContext dbContext, TimeProvider timeProvider) : ILanguageService
{
    private const string LikeEscape = @"\";

    public async Task<CreateLanguagesResult> CreateAsync(
        IReadOnlyList<Language> languages,
        CancellationToken cancellationToken)
    {
        List<string> codes = [.. languages.Select(language => language.Code)];
        List<string> takenCodes = await dbContext.Languages
            .Where(language => codes.Contains(language.Code))
            .Select(language => language.Code)
            .ToListAsync(cancellationToken);

        if (takenCodes.Count > 0)
        {
            return new CreateLanguagesResult([], takenCodes);
        }

        DateTimeOffset now = timeProvider.GetUtcNow();
        foreach (Language language in languages)
        {
            language.Id = Guid.CreateVersion7();
            language.CreatedAt = now;
        }

        dbContext.Languages.AddRange(languages);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new CreateLanguagesResult(languages, []);
    }

    public async Task<UpdateLanguagesResult> UpdateAsync(
        IReadOnlyList<Language> languages,
        CancellationToken cancellationToken)
    {
        List<Guid> ids = [.. languages.Select(language => language.Id)];
        List<Language> existingLanguages = await dbContext.Languages
            .Where(language => ids.Contains(language.Id))
            .ToListAsync(cancellationToken);
        List<Guid> missingIds = [.. ids.Except(existingLanguages.Select(language => language.Id))];

        if (missingIds.Count > 0)
        {
            return new UpdateLanguagesResult([], missingIds, []);
        }

        List<string> codes = [.. languages.Select(language => language.Code)];
        List<string> takenCodes = await dbContext.Languages
            .Where(language => codes.Contains(language.Code) && !ids.Contains(language.Id))
            .Select(language => language.Code)
            .ToListAsync(cancellationToken);

        if (takenCodes.Count > 0)
        {
            return new UpdateLanguagesResult([], [], takenCodes);
        }

        foreach (Language existingLanguage in existingLanguages)
        {
            Language language = languages.First(language => language.Id == existingLanguage.Id);
            existingLanguage.Code = language.Code;
            existingLanguage.Name = language.Name;
            existingLanguage.NativeName = language.NativeName;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return new UpdateLanguagesResult(
            [.. ids.Select(id => existingLanguages.First(language => language.Id == id))],
            [],
            []);
    }

    public async Task<IReadOnlyList<Guid>> DeleteAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken)
    {
        List<Language> existingLanguages = await dbContext.Languages
            .Where(language => ids.Contains(language.Id))
            .ToListAsync(cancellationToken);
        List<Guid> missingIds = [.. ids.Except(existingLanguages.Select(language => language.Id))];

        if (missingIds.Count > 0)
        {
            return missingIds;
        }

        dbContext.Languages.RemoveRange(existingLanguages);
        await dbContext.SaveChangesAsync(cancellationToken);

        return [];
    }

    public async Task<LanguagesPage> GetAllAsync(
        int first,
        int rows,
        string? globalFilter,
        CancellationToken cancellationToken)
    {
        IQueryable<Language> matching = dbContext.Languages.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(globalFilter))
        {
            string pattern = $"%{EscapeLikePattern(globalFilter.Trim())}%";
            matching = matching.Where(language =>
                EF.Functions.ILike(language.Code, pattern, LikeEscape)
                || EF.Functions.ILike(language.Name, pattern, LikeEscape)
                || EF.Functions.ILike(language.NativeName, pattern, LikeEscape));
        }

        int totalRecords = await matching.CountAsync(cancellationToken);
        List<Language> items = await matching
            .OrderBy(language => language.Code)
            .Skip(first)
            .Take(rows)
            .ToListAsync(cancellationToken);

        return new LanguagesPage(items, totalRecords);
    }

    public async Task<IReadOnlyList<Language>> GetByIdsAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken)
    {
        List<Language> languages = await dbContext.Languages
            .AsNoTracking()
            .Where(language => ids.Contains(language.Id))
            .ToListAsync(cancellationToken);

        return [.. ids.Select(id => languages.Find(language => language.Id == id)).OfType<Language>()];
    }

    private static string EscapeLikePattern(string text) =>
        text.Replace(LikeEscape, LikeEscape + LikeEscape, StringComparison.Ordinal)
            .Replace("%", LikeEscape + "%", StringComparison.Ordinal)
            .Replace("_", LikeEscape + "_", StringComparison.Ordinal);
}
