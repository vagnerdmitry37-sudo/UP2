using Microsoft.EntityFrameworkCore;

using UP.Application.Images;
using UP.Application.Vehicles;
using UP.Domain.ContentLanguages;
using UP.Domain.Images;
using UP.Domain.Vehicles;
using UP.Infrastructure.Ordering;
using UP.Infrastructure.Persistence;
using UP.Infrastructure.Translations;

namespace UP.Infrastructure.Vehicles;

internal sealed class VehicleService(
    AppDbContext dbContext,
    IImageService imageService,
    TimeProvider timeProvider) : IVehicleService
{
    private const string LikeEscape = @"\";

    public async Task<CreateVehiclesResult> CreateAsync(
        IReadOnlyList<Vehicle> vehicles,
        CancellationToken cancellationToken)
    {
        VehicleTranslationsError? translationsError =
            await CheckTranslationsAsync(vehicles, cancellationToken);

        if (translationsError is not null)
        {
            return new CreateVehiclesResult([], translationsError);
        }

        DateTimeOffset now = timeProvider.GetUtcNow();
        int sortOrder = await SortOrdering.NextSortOrderAsync(dbContext.Vehicles, cancellationToken);
        foreach (Vehicle vehicle in vehicles)
        {
            vehicle.Id = Guid.CreateVersion7();
            vehicle.SortOrder = sortOrder++;
            vehicle.CreatedAt = now;
        }

        dbContext.Vehicles.AddRange(vehicles);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new CreateVehiclesResult(vehicles, null);
    }

    public async Task<VehiclesPage> GetAllAsync(
        int first,
        int rows,
        string? globalFilter,
        CancellationToken cancellationToken)
    {
        IQueryable<Vehicle> matching = dbContext.Vehicles.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(globalFilter))
        {
            string pattern = $"%{EscapeLikePattern(globalFilter.Trim())}%";
            matching = matching.Where(vehicle =>
                EF.Functions.ILike(TranslatedTextFunctions.AllLanguages(vehicle.Name), pattern, LikeEscape));
        }

        string defaultLanguageCode = await dbContext.ContentLanguages
            .Where(language => language.IsDefault)
            .Select(language => language.Code)
            .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;

        int totalRecords = await matching.CountAsync(cancellationToken);
        List<Vehicle> items = await matching
            .OrderBy(vehicle => vehicle.SortOrder)
            .ThenBy(vehicle => vehicle.Id)
            .Skip(first)
            .Take(rows)
            .ToListAsync(cancellationToken);

        IReadOnlyDictionary<Guid, string> thumbnailUrls = await imageService.GetCoverThumbnailUrlsAsync(
            ImageEntityType.Vehicle,
            [.. items.Select(vehicle => vehicle.Id)],
            cancellationToken);

        return new VehiclesPage(items, totalRecords, defaultLanguageCode, thumbnailUrls);
    }

    public Task<bool> MoveAsync(Guid id, Guid targetId, CancellationToken cancellationToken) =>
        SortOrdering.MoveAsync(dbContext, dbContext.Vehicles, id, targetId, cancellationToken);

    public async Task<IReadOnlyList<VehicleDetails>> GetByIdsAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken)
    {
        List<Vehicle> vehicles = await dbContext.Vehicles
            .AsNoTracking()
            .Where(vehicle => ids.Contains(vehicle.Id))
            .ToListAsync(cancellationToken);

        IReadOnlyList<PublicImage> images = await imageService.GetAllAsync(
            ImageEntityType.Vehicle,
            ids,
            cancellationToken);

        return
        [
            .. ids
                .Select(id => vehicles.Find(vehicle => vehicle.Id == id))
                .OfType<Vehicle>()
                .Select(vehicle => new VehicleDetails(
                    vehicle,
                    [.. images.Where(image => image.EntityId == vehicle.Id)])),
        ];
    }

    public async Task<UpdateVehiclesResult> UpdateAsync(
        IReadOnlyList<Vehicle> vehicles,
        CancellationToken cancellationToken)
    {
        List<Guid> ids = [.. vehicles.Select(vehicle => vehicle.Id)];
        List<Vehicle> existingVehicles = await dbContext.Vehicles
            .Where(vehicle => ids.Contains(vehicle.Id))
            .ToListAsync(cancellationToken);
        List<Guid> missingIds = [.. ids.Except(existingVehicles.Select(vehicle => vehicle.Id))];

        if (missingIds.Count > 0)
        {
            return new UpdateVehiclesResult([], missingIds, null);
        }

        VehicleTranslationsError? translationsError =
            await CheckTranslationsAsync(vehicles, cancellationToken);

        if (translationsError is not null)
        {
            return new UpdateVehiclesResult([], [], translationsError);
        }

        foreach (Vehicle existingVehicle in existingVehicles)
        {
            Vehicle vehicle = vehicles.First(vehicle => vehicle.Id == existingVehicle.Id);
            existingVehicle.Name = vehicle.Name;
            existingVehicle.Description = vehicle.Description;
            existingVehicle.PassengerCapacity = vehicle.PassengerCapacity;
            existingVehicle.LargeSuitcases = vehicle.LargeSuitcases;
            existingVehicle.SmallSuitcases = vehicle.SmallSuitcases;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return new UpdateVehiclesResult(
            [.. ids.Select(id => existingVehicles.First(vehicle => vehicle.Id == id))],
            [],
            null);
    }

    public async Task<DeleteVehiclesResult> DeleteAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken)
    {
        List<Vehicle> existingVehicles = await dbContext.Vehicles
            .Where(vehicle => ids.Contains(vehicle.Id))
            .ToListAsync(cancellationToken);
        List<Guid> missingIds = [.. ids.Except(existingVehicles.Select(vehicle => vehicle.Id))];

        if (missingIds.Count > 0)
        {
            return new DeleteVehiclesResult(missingIds, []);
        }

        List<Guid> idsInProducts = await dbContext.Products
            .SelectMany(product => product.Vehicles)
            .Where(link => ids.Contains(link.VehicleId))
            .Select(link => link.VehicleId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (idsInProducts.Count > 0)
        {
            return new DeleteVehiclesResult([], idsInProducts);
        }

        dbContext.Vehicles.RemoveRange(existingVehicles);
        await dbContext.SaveChangesAsync(cancellationToken);

        await imageService.DeleteAllAsync(ImageEntityType.Vehicle, ids, cancellationToken);

        return new DeleteVehiclesResult([], []);
    }

    private async Task<VehicleTranslationsError?> CheckTranslationsAsync(
        IReadOnlyList<Vehicle> vehicles,
        CancellationToken cancellationToken)
    {
        List<ContentLanguage> languages = await dbContext.ContentLanguages.AsNoTracking().ToListAsync(cancellationToken);
        ContentLanguage? defaultLanguage = languages.Find(language => language.IsDefault);
        HashSet<string> languageCodes = [.. languages.Select(language => language.Code)];

        List<string> unknownLanguageCodes =
        [
            .. vehicles
                .SelectMany(vehicle => vehicle.Texts())
                .SelectMany(text => text.Keys)
                .Distinct()
                .Where(languageCode => !languageCodes.Contains(languageCode))
                .Order(StringComparer.Ordinal),
        ];

        if (unknownLanguageCodes.Count > 0 || defaultLanguage is null)
        {
            return new VehicleTranslationsError(unknownLanguageCodes, defaultLanguage?.Code, []);
        }

        List<string> incompleteLanguageCodes =
        [
            .. languages
                .Where(language => vehicles.Any(vehicle => !HasRequiredTexts(vehicle, language)))
                .OrderByDescending(language => language.IsDefault)
                .ThenBy(language => language.Code, StringComparer.Ordinal)
                .Select(language => language.Code),
        ];

        return incompleteLanguageCodes.Count > 0
            ? new VehicleTranslationsError([], defaultLanguage.Code, incompleteLanguageCodes)
            : null;
    }

    private static bool HasRequiredTexts(Vehicle vehicle, ContentLanguage language)
    {
        bool used = language.IsDefault || vehicle.Texts().Any(text => text.ContainsKey(language.Code));

        return !used || vehicle.RequiredTexts().All(text => text.ContainsKey(language.Code));
    }

    private static string EscapeLikePattern(string text) =>
        text.Replace(LikeEscape, LikeEscape + LikeEscape, StringComparison.Ordinal)
            .Replace("%", LikeEscape + "%", StringComparison.Ordinal)
            .Replace("_", LikeEscape + "_", StringComparison.Ordinal);
}
