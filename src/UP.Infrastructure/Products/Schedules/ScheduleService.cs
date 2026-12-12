using Microsoft.EntityFrameworkCore;

using UP.Application.Products.Schedules;
using UP.Domain.Schedules;
using UP.Infrastructure.Persistence;

namespace UP.Infrastructure.Products.Schedules;

internal sealed class ScheduleService(AppDbContext dbContext) : IScheduleService
{
    public async Task<Schedule?> GetAsync(Guid productId, CancellationToken cancellationToken) =>
        await dbContext.Schedules
            .AsNoTracking()
            .SingleOrDefaultAsync(schedule => schedule.ProductId == productId, cancellationToken);

    public async Task<Schedule?> CreateOrUpdateAsync(Schedule schedule, CancellationToken cancellationToken)
    {
        if (!await dbContext.Products.AnyAsync(product => product.Id == schedule.ProductId, cancellationToken))
        {
            return null;
        }

        Schedule? existingSchedule = await dbContext.Schedules
            .SingleOrDefaultAsync(existing => existing.ProductId == schedule.ProductId, cancellationToken);

        if (existingSchedule is null)
        {
            schedule.Id = Guid.CreateVersion7();
            dbContext.Schedules.Add(schedule);
            await dbContext.SaveChangesAsync(cancellationToken);
            return schedule;
        }

        existingSchedule.Availability = schedule.Availability;
        existingSchedule.ActiveFrom = schedule.ActiveFrom;
        existingSchedule.ActiveTo = schedule.ActiveTo;
        existingSchedule.DailyDepartureTimes = schedule.DailyDepartureTimes;
        existingSchedule.WeekdayDepartures = schedule.WeekdayDepartures;
        existingSchedule.Overrides = schedule.Overrides;
        await dbContext.SaveChangesAsync(cancellationToken);

        return existingSchedule;
    }

    public async Task<IReadOnlyList<ScheduledDeparture>?> GetDeparturesAsync(
        Guid productId,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken)
    {
        if (!await dbContext.Products.AnyAsync(product => product.Id == productId, cancellationToken))
        {
            return null;
        }

        Schedule? schedule = await GetAsync(productId, cancellationToken);

        return schedule is null ? [] : ScheduleDepartures.Between(schedule, from, to);
    }
}
