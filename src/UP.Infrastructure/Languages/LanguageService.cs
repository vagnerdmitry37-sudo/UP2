using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

using UP.Application.Languages;
using UP.Domain.Languages;
using UP.Domain.Products;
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

        bool hasDefault = await dbContext.Languages.AnyAsync(language => language.IsDefault, cancellationToken);

        DateTimeOffset now = timeProvider.GetUtcNow();
        foreach (Language language in languages)
        {
            language.Id = Guid.CreateVersion7();
            language.CreatedAt = now;
            language.IsDefault = false;
        }

        if (!hasDefault)
        {
            languages[0].IsDefault = true;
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

    public async Task<UpdateDefaultLanguageResult> UpdateDefaultLanguageAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        Language? newDefault = await dbContext.Languages.FirstOrDefaultAsync(language => language.Id == id, cancellationToken);
        if (newDefault is null || newDefault.IsDefault)
        {
            return new UpdateDefaultLanguageResult(newDefault, []);
        }

        List<Product> products = await dbContext.Products
            .Include(product => product.Translations)
            .ToListAsync(cancellationToken);
        List<string> productNamesWithoutTranslation =
        [
            .. products
                .Where(product => !product.Translations.Exists(translation => translation.LanguageId == id))
                .Select(product => product.Name)
                .Order(StringComparer.Ordinal),
        ];

        if (productNamesWithoutTranslation.Count > 0)
        {
            return new UpdateDefaultLanguageResult(newDefault, productNamesWithoutTranslation);
        }

        Language? oldDefault = await dbContext.Languages.FirstOrDefaultAsync(language => language.IsDefault, cancellationToken);
        if (oldDefault is not null)
        {
            foreach (Product product in products)
            {
                SwapDefaultText(product, oldDefault.Id, id);
            }

            oldDefault.IsDefault = false;
        }

        newDefault.IsDefault = true;
        await SaveWithDefaultAsync(id, cancellationToken);

        return new UpdateDefaultLanguageResult(newDefault, []);
    }

    public async Task<DeleteLanguagesResult> DeleteAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken)
    {
        List<Language> existingLanguages = await dbContext.Languages
            .Where(language => ids.Contains(language.Id))
            .ToListAsync(cancellationToken);
        List<Guid> missingIds = [.. ids.Except(existingLanguages.Select(language => language.Id))];

        if (missingIds.Count > 0)
        {
            return new DeleteLanguagesResult(missingIds, null, []);
        }

        Language? defaultLanguage = existingLanguages.Find(language => language.IsDefault);
        if (defaultLanguage is not null)
        {
            return new DeleteLanguagesResult([], defaultLanguage.Code, []);
        }

        List<string> codesInTranslations = await dbContext.Set<ProductTranslation>()
            .Where(translation => ids.Contains(translation.LanguageId))
            .Select(translation => translation.Language!.Code)
            .Distinct()
            .OrderBy(code => code)
            .ToListAsync(cancellationToken);

        if (codesInTranslations.Count > 0)
        {
            return new DeleteLanguagesResult([], null, codesInTranslations);
        }

        dbContext.Languages.RemoveRange(existingLanguages);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new DeleteLanguagesResult([], null, []);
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
            .OrderByDescending(language => language.IsDefault)
            .ThenBy(language => language.Code)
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

    private static void SwapDefaultText(Product product, Guid oldDefaultId, Guid newDefaultId)
    {
        ProductTranslation newDefaultText =
            product.Translations.First(translation => translation.LanguageId == newDefaultId);
        product.Translations.Remove(newDefaultText);
        product.Translations.Add(new ProductTranslation
        {
            ProductId = product.Id,
            LanguageId = oldDefaultId,
            Name = product.Name,
            ShortDescription = product.ShortDescription,
            SeoDescription = product.SeoDescription,
        });

        product.Name = newDefaultText.Name;
        product.ShortDescription = newDefaultText.ShortDescription;
        product.SeoDescription = newDefaultText.SeoDescription;
    }

    private async Task SaveWithDefaultAsync(Guid newDefaultId, CancellationToken cancellationToken)
    {
        IExecutionStrategy strategy = dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using IDbContextTransaction transaction =
                await dbContext.Database.BeginTransactionAsync(cancellationToken);

            await dbContext.Languages
                .Where(language => language.IsDefault && language.Id != newDefaultId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(language => language.IsDefault, false), cancellationToken);

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });
    }

    private static string EscapeLikePattern(string text) =>
        text.Replace(LikeEscape, LikeEscape + LikeEscape, StringComparison.Ordinal)
            .Replace("%", LikeEscape + "%", StringComparison.Ordinal)
            .Replace("_", LikeEscape + "_", StringComparison.Ordinal);
}
