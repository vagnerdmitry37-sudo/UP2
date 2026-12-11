using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

using UP.Application.ContentLanguages;
using UP.Domain.ContentLanguages;
using UP.Domain.MeetingPoints;
using UP.Domain.Products;
using UP.Domain.Translations;
using UP.Domain.Vehicles;
using UP.Infrastructure.Ordering;
using UP.Infrastructure.Persistence;

namespace UP.Infrastructure.ContentLanguages;

internal sealed class ContentLanguageService(AppDbContext dbContext, TimeProvider timeProvider) : IContentLanguageService
{
    private const string LikeEscape = @"\";

    public async Task<CreateContentLanguagesResult> CreateAsync(
        IReadOnlyList<ContentLanguage> languages,
        CancellationToken cancellationToken)
    {
        List<string> codes = [.. languages.Select(language => language.Code)];
        List<string> takenCodes = await dbContext.ContentLanguages
            .Where(language => codes.Contains(language.Code))
            .Select(language => language.Code)
            .ToListAsync(cancellationToken);

        if (takenCodes.Count > 0)
        {
            return new CreateContentLanguagesResult([], takenCodes);
        }

        bool hasDefault = await dbContext.ContentLanguages.AnyAsync(language => language.IsDefault, cancellationToken);

        DateTimeOffset now = timeProvider.GetUtcNow();
        int sortOrder = await SortOrdering.NextSortOrderAsync(dbContext.ContentLanguages, cancellationToken);
        foreach (ContentLanguage language in languages)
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

        dbContext.ContentLanguages.AddRange(languages);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new CreateContentLanguagesResult(languages, []);
    }

    public async Task<UpdateContentLanguagesResult> UpdateAsync(
        IReadOnlyList<ContentLanguage> languages,
        CancellationToken cancellationToken)
    {
        List<Guid> ids = [.. languages.Select(language => language.Id)];
        List<ContentLanguage> existingLanguages = await dbContext.ContentLanguages
            .Where(language => ids.Contains(language.Id))
            .ToListAsync(cancellationToken);
        List<Guid> missingIds = [.. ids.Except(existingLanguages.Select(language => language.Id))];

        if (missingIds.Count > 0)
        {
            return new UpdateContentLanguagesResult([], missingIds);
        }

        foreach (ContentLanguage existingLanguage in existingLanguages)
        {
            ContentLanguage language = languages.First(language => language.Id == existingLanguage.Id);
            existingLanguage.Name = language.Name;
            existingLanguage.NativeName = language.NativeName;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return new UpdateContentLanguagesResult(
            [.. ids.Select(id => existingLanguages.First(language => language.Id == id))],
            []);
    }

    public async Task<UpdateDefaultContentLanguageResult> UpdateDefaultLanguageAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        ContentLanguage? newDefault = await dbContext.ContentLanguages.FirstOrDefaultAsync(language => language.Id == id, cancellationToken);
        if (newDefault is null || newDefault.IsDefault)
        {
            return new UpdateDefaultContentLanguageResult(newDefault, [], [], []);
        }

        string oldDefaultCode = await dbContext.ContentLanguages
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
            return new UpdateDefaultContentLanguageResult(
                newDefault,
                productNamesWithoutTranslation,
                meetingPointNamesWithoutTranslation,
                vehicleNamesWithoutTranslation);
        }

        newDefault.IsDefault = true;
        await SaveWithDefaultAsync(id, cancellationToken);

        return new UpdateDefaultContentLanguageResult(newDefault, [], [], []);
    }

    public async Task<DeleteContentLanguagesResult> DeleteAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken)
    {
        List<ContentLanguage> existingLanguages = await dbContext.ContentLanguages
            .Where(language => ids.Contains(language.Id))
            .ToListAsync(cancellationToken);
        List<Guid> missingIds = [.. ids.Except(existingLanguages.Select(language => language.Id))];

        if (missingIds.Count > 0)
        {
            return new DeleteContentLanguagesResult(missingIds, null, []);
        }

        ContentLanguage? defaultLanguage = existingLanguages.Find(language => language.IsDefault);
        if (defaultLanguage is not null)
        {
            return new DeleteContentLanguagesResult([], defaultLanguage.Code, []);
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
            return new DeleteContentLanguagesResult([], null, codesInTranslations);
        }

        dbContext.ContentLanguages.RemoveRange(existingLanguages);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new DeleteContentLanguagesResult([], null, []);
    }

    public async Task<ContentLanguagesPage> GetAllAsync(
        int first,
        int rows,
        string? globalFilter,
        CancellationToken cancellationToken)
    {
        IQueryable<ContentLanguage> matching = dbContext.ContentLanguages.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(globalFilter))
        {
            string pattern = $"%{EscapeLikePattern(globalFilter.Trim())}%";
            matching = matching.Where(language =>
                EF.Functions.ILike(language.Code, pattern, LikeEscape)
                || EF.Functions.ILike(language.Name, pattern, LikeEscape)
                || EF.Functions.ILike(language.NativeName, pattern, LikeEscape));
        }

        int totalRecords = await matching.CountAsync(cancellationToken);
        List<ContentLanguage> items = await matching
            .OrderBy(language => language.SortOrder)
            .ThenBy(language => language.Id)
            .Skip(first)
            .Take(rows)
            .ToListAsync(cancellationToken);

        return new ContentLanguagesPage(items, totalRecords);
    }

    public Task<bool> MoveAsync(Guid id, Guid targetId, CancellationToken cancellationToken) =>
        SortOrdering.MoveAsync(dbContext, dbContext.ContentLanguages, id, targetId, cancellationToken);

    public async Task<IReadOnlyList<ContentLanguage>> GetByIdsAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken)
    {
        List<ContentLanguage> languages = await dbContext.ContentLanguages
            .AsNoTracking()
            .Where(language => ids.Contains(language.Id))
            .ToListAsync(cancellationToken);

        return [.. ids.Select(id => languages.Find(language => language.Id == id)).OfType<ContentLanguage>()];
    }

    private async Task SaveWithDefaultAsync(Guid newDefaultId, CancellationToken cancellationToken)
    {
        IExecutionStrategy strategy = dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using IDbContextTransaction transaction =
                await dbContext.Database.BeginTransactionAsync(cancellationToken);

            await dbContext.ContentLanguages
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
