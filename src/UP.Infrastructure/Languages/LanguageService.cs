using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

using UP.Application.Languages;
using UP.Domain.Languages;
using UP.Domain.MeetingPoints;
using UP.Domain.Products;
using UP.Domain.Translations;
using UP.Domain.Vehicles;
using UP.Infrastructure.Ordering;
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
        int sortOrder = await SortOrdering.NextSortOrderAsync(dbContext.Languages, cancellationToken);
        foreach (Language language in languages)
        {
            language.Id = Guid.CreateVersion7();
            language.SortOrder = sortOrder++;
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
            return new UpdateLanguagesResult([], missingIds);
        }

        foreach (Language existingLanguage in existingLanguages)
        {
            Language language = languages.First(language => language.Id == existingLanguage.Id);
            existingLanguage.Name = language.Name;
            existingLanguage.NativeName = language.NativeName;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return new UpdateLanguagesResult(
            [.. ids.Select(id => existingLanguages.First(language => language.Id == id))],
            []);
    }

    public async Task<UpdateDefaultLanguageResult> UpdateDefaultLanguageAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        Language? newDefault = await dbContext.Languages.FirstOrDefaultAsync(language => language.Id == id, cancellationToken);
        if (newDefault is null || newDefault.IsDefault)
        {
            return new UpdateDefaultLanguageResult(newDefault, [], [], []);
        }

        string oldDefaultCode = await dbContext.Languages
            .Where(language => language.IsDefault)
            .Select(language => language.Code)
            .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;
        List<Product> products = await dbContext.Products
            .AsNoTracking()
            .Include(product => product.PlanSteps)
            .ToListAsync(cancellationToken);
        List<string> productNamesWithoutTranslation =
        [
            .. products
                .Where(product =>
                    product.RequiredTexts().Any(text => !text.ContainsKey(newDefault.Code))
                    || product.PlanSteps.Exists(step =>
                        step.RequiredTexts().Any(text => !text.ContainsKey(newDefault.Code))))
                .Select(product => TranslatedTexts.InLanguage(product.Name, oldDefaultCode))
                .Order(StringComparer.Ordinal),
        ];

        List<MeetingPoint> meetingPoints = await dbContext.MeetingPoints.AsNoTracking().ToListAsync(cancellationToken);
        List<string> meetingPointNamesWithoutTranslation =
        [
            .. meetingPoints
                .Where(meetingPoint => meetingPoint.RequiredTexts().Any(text => !text.ContainsKey(newDefault.Code)))
                .Select(meetingPoint => TranslatedTexts.InLanguage(meetingPoint.Name, oldDefaultCode))
                .Order(StringComparer.Ordinal),
        ];

        List<Vehicle> vehicles = await dbContext.Vehicles.AsNoTracking().ToListAsync(cancellationToken);
        List<string> vehicleNamesWithoutTranslation =
        [
            .. vehicles
                .Where(vehicle => vehicle.RequiredTexts().Any(text => !text.ContainsKey(newDefault.Code)))
                .Select(vehicle => TranslatedTexts.InLanguage(vehicle.Name, oldDefaultCode))
                .Order(StringComparer.Ordinal),
        ];

        if (productNamesWithoutTranslation.Count > 0
            || meetingPointNamesWithoutTranslation.Count > 0
            || vehicleNamesWithoutTranslation.Count > 0)
        {
            return new UpdateDefaultLanguageResult(
                newDefault,
                productNamesWithoutTranslation,
                meetingPointNamesWithoutTranslation,
                vehicleNamesWithoutTranslation);
        }

        newDefault.IsDefault = true;
        await SaveWithDefaultAsync(id, cancellationToken);

        return new UpdateDefaultLanguageResult(newDefault, [], [], []);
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

        List<Product> products = await dbContext.Products
            .AsNoTracking()
            .Include(product => product.PlanSteps)
            .ToListAsync(cancellationToken);
        List<MeetingPoint> meetingPoints = await dbContext.MeetingPoints.AsNoTracking().ToListAsync(cancellationToken);
        List<Vehicle> vehicles = await dbContext.Vehicles.AsNoTracking().ToListAsync(cancellationToken);
        List<string> codesInTranslations =
        [
            .. existingLanguages
                .Where(language =>
                    products.Any(product =>
                        product.Texts().Any(text => text.ContainsKey(language.Code))
                        || product.PlanSteps.Exists(step => step.Texts().Any(text => text.ContainsKey(language.Code))))
                    || meetingPoints.Any(meetingPoint =>
                        meetingPoint.Texts().Any(text => text.ContainsKey(language.Code)))
                    || vehicles.Any(vehicle => vehicle.Texts().Any(text => text.ContainsKey(language.Code))))
                .Select(language => language.Code)
                .Order(StringComparer.Ordinal),
        ];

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
            .OrderBy(language => language.SortOrder)
            .ThenBy(language => language.Id)
            .Skip(first)
            .Take(rows)
            .ToListAsync(cancellationToken);

        return new LanguagesPage(items, totalRecords);
    }

    public Task<bool> MoveAsync(Guid id, Guid targetId, CancellationToken cancellationToken) =>
        SortOrdering.MoveAsync(dbContext, dbContext.Languages, id, targetId, cancellationToken);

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
