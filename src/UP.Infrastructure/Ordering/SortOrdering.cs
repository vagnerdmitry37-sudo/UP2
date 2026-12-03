using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

using UP.Domain.Ordering;
using UP.Infrastructure.Persistence;

namespace UP.Infrastructure.Ordering;

internal static class SortOrdering
{
    public static async Task<int> NextSortOrderAsync<T>(IQueryable<T> scope, CancellationToken cancellationToken)
        where T : class, ISortable =>
        (await scope.MaxAsync(item => (int?)item.SortOrder, cancellationToken) ?? -1) + 1;

    public static async Task<bool> MoveAsync<T>(
        AppDbContext dbContext,
        IQueryable<T> scope,
        Guid id,
        Guid targetId,
        CancellationToken cancellationToken)
        where T : class, ISortable
    {
        var positions = await scope
            .Where(item => item.Id == id || item.Id == targetId)
            .Select(item => new { item.Id, item.SortOrder })
            .ToListAsync(cancellationToken);

        int? from = positions.Find(position => position.Id == id)?.SortOrder;
        int? to = positions.Find(position => position.Id == targetId)?.SortOrder;
        if (from is null || to is null)
        {
            return false;
        }

        if (id == targetId)
        {
            return true;
        }

        IExecutionStrategy strategy = dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using IDbContextTransaction transaction =
                await dbContext.Database.BeginTransactionAsync(cancellationToken);

            if (from < to)
            {
                await scope
                    .Where(item => item.SortOrder > from && item.SortOrder <= to)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(item => item.SortOrder, item => item.SortOrder - 1),
                        cancellationToken);
            }
            else
            {
                await scope
                    .Where(item => item.SortOrder >= to && item.SortOrder < from)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(item => item.SortOrder, item => item.SortOrder + 1),
                        cancellationToken);
            }

            await scope
                .Where(item => item.Id == id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.SortOrder, to.Value), cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        });

        return true;
    }
}
