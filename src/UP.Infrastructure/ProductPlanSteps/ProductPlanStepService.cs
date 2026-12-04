using Microsoft.EntityFrameworkCore;

using UP.Application.ProductPlanSteps;
using UP.Domain.Languages;
using UP.Domain.Products;
using UP.Infrastructure.Ordering;
using UP.Infrastructure.Persistence;

namespace UP.Infrastructure.ProductPlanSteps;

internal sealed class ProductPlanStepService(AppDbContext dbContext) : IProductPlanStepService
{
    public async Task<ProductPlanStepsPage?> GetAllAsync(
        Guid productId,
        int first,
        int rows,
        CancellationToken cancellationToken)
    {
        if (!await dbContext.Products.AnyAsync(product => product.Id == productId, cancellationToken))
        {
            return null;
        }

        IQueryable<ProductPlanStep> productSteps = dbContext.Set<ProductPlanStep>()
            .AsNoTracking()
            .Where(step => step.ProductId == productId);
        int totalRecords = await productSteps.CountAsync(cancellationToken);
        List<ProductPlanStep> steps = await productSteps
            .OrderBy(step => step.SortOrder)
            .ThenBy(step => step.Id)
            .Skip(first)
            .Take(rows)
            .ToListAsync(cancellationToken);

        return new ProductPlanStepsPage(steps, totalRecords);
    }

    public Task<bool> MoveAsync(Guid productId, Guid id, Guid targetId, CancellationToken cancellationToken) =>
        SortOrdering.MoveAsync(
            dbContext,
            dbContext.Set<ProductPlanStep>().Where(step => step.ProductId == productId),
            id,
            targetId,
            cancellationToken);

    public async Task<IReadOnlyList<ProductPlanStep>?> GetByIdsAsync(
        Guid productId,
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken)
    {
        if (!await dbContext.Products.AnyAsync(product => product.Id == productId, cancellationToken))
        {
            return null;
        }

        List<ProductPlanStep> steps = await dbContext.Set<ProductPlanStep>()
            .AsNoTracking()
            .Where(step => step.ProductId == productId && ids.Contains(step.Id))
            .ToListAsync(cancellationToken);

        return [.. ids.Select(id => steps.Find(step => step.Id == id)).OfType<ProductPlanStep>()];
    }

    public async Task<ProductPlanStepsResult> CreateAsync(
        Guid productId,
        IReadOnlyList<ProductPlanStep> steps,
        CancellationToken cancellationToken)
    {
        Product? product = await LoadProductAsync(productId, cancellationToken);
        if (product is null)
        {
            return ProductNotFound(productId);
        }

        string? translationsError = await CheckTranslationsAsync(steps, cancellationToken);
        if (translationsError is not null)
        {
            return new ProductPlanStepsResult([], ProductPlanStepError.Translations, translationsError);
        }

        int sortOrder = product.PlanSteps.Select(step => step.SortOrder).DefaultIfEmpty(-1).Max() + 1;
        foreach (ProductPlanStep step in steps)
        {
            step.Id = Guid.CreateVersion7();
            step.SortOrder = sortOrder++;
        }

        product.PlanSteps.AddRange(steps);

        await dbContext.SaveChangesAsync(cancellationToken);

        return new ProductPlanStepsResult(steps);
    }

    public async Task<ProductPlanStepsResult> UpdateAsync(
        Guid productId,
        IReadOnlyList<ProductPlanStep> steps,
        CancellationToken cancellationToken)
    {
        Product? product = await LoadProductAsync(productId, cancellationToken);
        if (product is null)
        {
            return ProductNotFound(productId);
        }

        List<Guid> missingIds = [.. steps
            .Select(step => step.Id)
            .Where(id => !product.PlanSteps.Exists(productStep => productStep.Id == id))];
        if (missingIds.Count > 0)
        {
            return StepsNotFound(missingIds);
        }

        string? translationsError = await CheckTranslationsAsync(steps, cancellationToken);
        if (translationsError is not null)
        {
            return new ProductPlanStepsResult([], ProductPlanStepError.Translations, translationsError);
        }

        List<ProductPlanStep> existingSteps =
            [.. steps.Select(step => product.PlanSteps.First(productStep => productStep.Id == step.Id))];

        for (int index = 0; index < steps.Count; index++)
        {
            ProductPlanStep step = steps[index];
            ProductPlanStep existingStep = existingSteps[index];
            existingStep.Icon = step.Icon;
            existingStep.StartTime = step.StartTime;
            existingStep.EndTime = step.EndTime;
            existingStep.Title = step.Title;
            existingStep.Description = step.Description;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return new ProductPlanStepsResult(existingSteps);
    }

    public async Task<ProductPlanStepsResult> DeleteAsync(
        Guid productId,
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken)
    {
        Product? product = await LoadProductAsync(productId, cancellationToken);
        if (product is null)
        {
            return ProductNotFound(productId);
        }

        List<Guid> missingIds = [.. ids.Where(id => !product.PlanSteps.Exists(step => step.Id == id))];
        if (missingIds.Count > 0)
        {
            return StepsNotFound(missingIds);
        }

        product.PlanSteps.RemoveAll(step => ids.Contains(step.Id));

        await dbContext.SaveChangesAsync(cancellationToken);

        return new ProductPlanStepsResult([]);
    }

    private Task<Product?> LoadProductAsync(Guid productId, CancellationToken cancellationToken) =>
        dbContext.Products
            .Include(product => product.PlanSteps)
            .SingleOrDefaultAsync(product => product.Id == productId, cancellationToken);

    private async Task<string?> CheckTranslationsAsync(
        IReadOnlyList<ProductPlanStep> steps,
        CancellationToken cancellationToken)
    {
        List<Language> languages = await dbContext.Languages.AsNoTracking().ToListAsync(cancellationToken);
        Language? defaultLanguage = languages.Find(language => language.IsDefault);
        HashSet<string> languageCodes = [.. languages.Select(language => language.Code)];

        List<string> unknownLanguageCodes =
        [
            .. steps
                .SelectMany(step => step.Texts())
                .SelectMany(text => text.Keys)
                .Distinct()
                .Where(languageCode => !languageCodes.Contains(languageCode))
                .Order(StringComparer.Ordinal),
        ];

        if (unknownLanguageCodes.Count > 0)
        {
            return $"Languages not found: {string.Join(", ", unknownLanguageCodes)}";
        }

        if (defaultLanguage is null)
        {
            return "Add a default language before creating plan steps.";
        }

        List<string> incompleteLanguageCodes =
        [
            .. languages
                .Where(language => steps.Any(step => !HasRequiredTexts(step, language)))
                .OrderByDescending(language => language.IsDefault)
                .ThenBy(language => language.Code, StringComparer.Ordinal)
                .Select(language => language.Code),
        ];

        return incompleteLanguageCodes.Count > 0
            ? $"Enter a title in {string.Join(", ", incompleteLanguageCodes)}. "
                + $"The default language ({defaultLanguage.Code}) always needs one."
            : null;
    }

    private static bool HasRequiredTexts(ProductPlanStep step, Language language)
    {
        bool used = language.IsDefault || step.Texts().Any(text => text.ContainsKey(language.Code));

        return !used || step.RequiredTexts().All(text => text.ContainsKey(language.Code));
    }

    private static ProductPlanStepsResult ProductNotFound(Guid productId) =>
        new([], ProductPlanStepError.ProductNotFound, $"Product {productId} not found.");

    private static ProductPlanStepsResult StepsNotFound(List<Guid> missingIds) =>
        new([], ProductPlanStepError.StepNotFound, $"Plan steps not found: {string.Join(", ", missingIds)}");
}
