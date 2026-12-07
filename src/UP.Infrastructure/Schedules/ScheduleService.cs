using Microsoft.EntityFrameworkCore;

using UP.Application.Schedules;
using UP.Domain.Schedules;
using UP.Infrastructure.Persistence;

namespace UP.Infrastructure.Schedules;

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
        existingSchedule.DurationMinutes = schedule.DurationMinutes;
        existingSchedule.DailyDepartureTimes = schedule.DailyDepartureTimes;
        existingSchedule.WeekdayDepartures = schedule.WeekdayDepartures;
        existingSchedule.DateDepartures = schedule.DateDepartures;
        existingSchedule.Overrides = schedule.Overrides;
        await dbContext.SaveChangesAsync(cancellationToken);

        return existingSchedule;
    }
}
