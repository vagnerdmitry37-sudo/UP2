using Microsoft.EntityFrameworkCore;

using UP.Application.Images;
using UP.Application.MeetingPoints;
using UP.Domain.ContentLanguages;
using UP.Domain.Images;
using UP.Domain.MeetingPoints;
using UP.Domain.Orders;
using UP.Infrastructure.Ordering;
using UP.Infrastructure.Persistence;
using UP.Infrastructure.Translations;

namespace UP.Infrastructure.MeetingPoints;

internal sealed class MeetingPointService(
    AppDbContext dbContext,
    IImageService imageService,
    TimeProvider timeProvider) : IMeetingPointService
{
    private const string LikeEscape = @"\";

    public async Task<CreateMeetingPointsResult> CreateAsync(
        IReadOnlyList<MeetingPoint> meetingPoints,
        CancellationToken cancellationToken)
    {
        MeetingPointTranslationsError? translationsError =
            await CheckTranslationsAsync(meetingPoints, cancellationToken);

        if (translationsError is not null)
        {
            return new CreateMeetingPointsResult([], translationsError);
        }

        DateTimeOffset now = timeProvider.GetUtcNow();
        int sortOrder = await SortOrdering.NextSortOrderAsync(dbContext.MeetingPoints, cancellationToken);
        foreach (MeetingPoint meetingPoint in meetingPoints)
        {
            meetingPoint.Id = Guid.CreateVersion7();
            meetingPoint.SortOrder = sortOrder++;
            meetingPoint.CreatedAt = now;
        }

        dbContext.MeetingPoints.AddRange(meetingPoints);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new CreateMeetingPointsResult(meetingPoints, null);
    }

    public async Task<MeetingPointsPage> GetAllAsync(
        int first,
        int rows,
        string? globalFilter,
        CancellationToken cancellationToken)
    {
        IQueryable<MeetingPoint> matching = dbContext.MeetingPoints.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(globalFilter))
        {
            string pattern = $"%{EscapeLikePattern(globalFilter.Trim())}%";
            matching = matching.Where(meetingPoint =>
                EF.Functions.ILike(TranslatedTextFunctions.AllLanguages(meetingPoint.Name), pattern, LikeEscape));
        }

        string defaultLanguageCode = await dbContext.ContentLanguages
            .Where(language => language.IsDefault)
            .Select(language => language.Code)
            .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;

        int totalRecords = await matching.CountAsync(cancellationToken);
        List<MeetingPoint> items = await matching
            .OrderBy(meetingPoint => meetingPoint.SortOrder)
            .ThenBy(meetingPoint => meetingPoint.Id)
            .Skip(first)
            .Take(rows)
            .ToListAsync(cancellationToken);

        IReadOnlyDictionary<Guid, string> thumbnailUrls = await imageService.GetCoverThumbnailUrlsAsync(
            ImageEntityType.MeetingPoint,
            [.. items.Select(meetingPoint => meetingPoint.Id)],
            cancellationToken);

        return new MeetingPointsPage(items, totalRecords, defaultLanguageCode, thumbnailUrls);
    }

    public Task<bool> MoveAsync(Guid id, Guid targetId, CancellationToken cancellationToken) =>
        SortOrdering.MoveAsync(dbContext, dbContext.MeetingPoints, id, targetId, cancellationToken);

    public async Task<IReadOnlyList<MeetingPointDetails>> GetByIdsAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken)
    {
        List<MeetingPoint> meetingPoints = await dbContext.MeetingPoints
            .AsNoTracking()
            .Where(meetingPoint => ids.Contains(meetingPoint.Id))
            .ToListAsync(cancellationToken);

        IReadOnlyList<PublicImage> images = await imageService.GetAllAsync(
            ImageEntityType.MeetingPoint,
            ids,
            cancellationToken);

        return
        [
            .. ids
                .Select(id => meetingPoints.Find(meetingPoint => meetingPoint.Id == id))
                .OfType<MeetingPoint>()
                .Select(meetingPoint => new MeetingPointDetails(
                    meetingPoint,
                    [.. images.Where(image => image.EntityId == meetingPoint.Id)])),
        ];
    }

    public async Task<UpdateMeetingPointsResult> UpdateAsync(
        IReadOnlyList<MeetingPoint> meetingPoints,
        CancellationToken cancellationToken)
    {
        List<Guid> ids = [.. meetingPoints.Select(meetingPoint => meetingPoint.Id)];
        List<MeetingPoint> existingMeetingPoints = await dbContext.MeetingPoints
            .Where(meetingPoint => ids.Contains(meetingPoint.Id))
            .ToListAsync(cancellationToken);
        List<Guid> missingIds = [.. ids.Except(existingMeetingPoints.Select(meetingPoint => meetingPoint.Id))];

        if (missingIds.Count > 0)
        {
            return new UpdateMeetingPointsResult([], missingIds, null);
        }

        MeetingPointTranslationsError? translationsError =
            await CheckTranslationsAsync(meetingPoints, cancellationToken);

        if (translationsError is not null)
        {
            return new UpdateMeetingPointsResult([], [], translationsError);
        }

        foreach (MeetingPoint existingMeetingPoint in existingMeetingPoints)
        {
            MeetingPoint meetingPoint = meetingPoints.First(meetingPoint => meetingPoint.Id == existingMeetingPoint.Id);
            existingMeetingPoint.Name = meetingPoint.Name;
            existingMeetingPoint.Description = meetingPoint.Description;
            existingMeetingPoint.MapUrl = meetingPoint.MapUrl;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return new UpdateMeetingPointsResult(
            [.. ids.Select(id => existingMeetingPoints.First(meetingPoint => meetingPoint.Id == id))],
            [],
            null);
    }

    public async Task<DeleteMeetingPointsResult> DeleteAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken)
    {
        List<MeetingPoint> existingMeetingPoints = await dbContext.MeetingPoints
            .Where(meetingPoint => ids.Contains(meetingPoint.Id))
            .ToListAsync(cancellationToken);
        List<Guid> missingIds = [.. ids.Except(existingMeetingPoints.Select(meetingPoint => meetingPoint.Id))];

        if (missingIds.Count > 0)
        {
            return new DeleteMeetingPointsResult(missingIds, []);
        }

        List<Guid> idsInProducts = await dbContext.Products
            .SelectMany(product => product.MeetingPoints)
            .Where(link => ids.Contains(link.MeetingPointId))
            .Select(link => link.MeetingPointId)
            .ToListAsync(cancellationToken);
        List<Guid> idsInOrders = await dbContext.Set<OrderItem>()
            .Where(item => item.MeetingPointId != null && ids.Contains(item.MeetingPointId.Value))
            .Select(item => item.MeetingPointId!.Value)
            .ToListAsync(cancellationToken);
        List<Guid> idsInUse = [.. idsInProducts.Concat(idsInOrders).Distinct()];

        if (idsInUse.Count > 0)
        {
            return new DeleteMeetingPointsResult([], idsInUse);
        }

        dbContext.MeetingPoints.RemoveRange(existingMeetingPoints);
        await dbContext.SaveChangesAsync(cancellationToken);

        await imageService.DeleteAllAsync(ImageEntityType.MeetingPoint, ids, cancellationToken);

        return new DeleteMeetingPointsResult([], []);
    }

    private async Task<MeetingPointTranslationsError?> CheckTranslationsAsync(
        IReadOnlyList<MeetingPoint> meetingPoints,
        CancellationToken cancellationToken)
    {
        List<ContentLanguage> languages = await dbContext.ContentLanguages.AsNoTracking().ToListAsync(cancellationToken);
        ContentLanguage? defaultLanguage = languages.Find(language => language.IsDefault);
        HashSet<string> languageCodes = [.. languages.Select(language => language.Code)];

        List<string> unknownLanguageCodes =
        [
            .. meetingPoints
                .SelectMany(meetingPoint => meetingPoint.Texts())
                .SelectMany(text => text.Keys)
                .Distinct()
                .Where(languageCode => !languageCodes.Contains(languageCode))
                .Order(StringComparer.Ordinal),
        ];

        if (unknownLanguageCodes.Count > 0 || defaultLanguage is null)
        {
            return new MeetingPointTranslationsError(unknownLanguageCodes, defaultLanguage?.Code, []);
        }

        List<string> incompleteLanguageCodes =
        [
            .. languages
                .Where(language => meetingPoints.Any(meetingPoint => !HasRequiredTexts(meetingPoint, language)))
                .OrderByDescending(language => language.IsDefault)
                .ThenBy(language => language.Code, StringComparer.Ordinal)
                .Select(language => language.Code),
        ];

        return incompleteLanguageCodes.Count > 0
            ? new MeetingPointTranslationsError([], defaultLanguage.Code, incompleteLanguageCodes)
            : null;
    }

    private static bool HasRequiredTexts(MeetingPoint meetingPoint, ContentLanguage language)
    {
        bool used = language.IsDefault || meetingPoint.Texts().Any(text => text.ContainsKey(language.Code));

        return !used || meetingPoint.RequiredTexts().All(text => text.ContainsKey(language.Code));
    }

    private static string EscapeLikePattern(string text) =>
        text.Replace(LikeEscape, LikeEscape + LikeEscape, StringComparison.Ordinal)
            .Replace("%", LikeEscape + "%", StringComparison.Ordinal)
            .Replace("_", LikeEscape + "_", StringComparison.Ordinal);
}
