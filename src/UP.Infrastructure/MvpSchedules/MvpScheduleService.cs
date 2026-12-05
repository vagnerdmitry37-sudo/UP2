using Microsoft.EntityFrameworkCore;

using UP.Application.MvpSchedules;
using UP.Domain.MvpSchedules;
using UP.Infrastructure.Persistence;

namespace UP.Infrastructure.MvpSchedules;

internal sealed class MvpScheduleService(AppDbContext dbContext) : IMvpScheduleService
{
    public async Task<MvpSchedule?> GetAsync(Guid productId, CancellationToken cancellationToken) =>
        await dbContext.MvpSchedules
            .AsNoTracking()
            .SingleOrDefaultAsync(schedule => schedule.ProductId == productId, cancellationToken);

    public async Task<MvpSchedule?> CreateOrUpdateAsync(MvpSchedule schedule, CancellationToken cancellationToken)
    {
        if (!await dbContext.Products.AnyAsync(product => product.Id == schedule.ProductId, cancellationToken))
        {
            return null;
        }

        MvpSchedule? existingSchedule = await dbContext.MvpSchedules
            .SingleOrDefaultAsync(existing => existing.ProductId == schedule.ProductId, cancellationToken);

        if (existingSchedule is null)
        {
            schedule.Id = Guid.CreateVersion7();
            dbContext.MvpSchedules.Add(schedule);
            await dbContext.SaveChangesAsync(cancellationToken);
            return schedule;
        }

        existingSchedule.Availability = schedule.Availability;
        existingSchedule.AvailableFrom = schedule.AvailableFrom;
        existingSchedule.AvailableTo = schedule.AvailableTo;
        existingSchedule.DurationMinutes = schedule.DurationMinutes;
        existingSchedule.DailyStartTimes = schedule.DailyStartTimes;
        existingSchedule.WeekdayDepartures = schedule.WeekdayDepartures;
        existingSchedule.DateDepartures = schedule.DateDepartures;
        existingSchedule.Exclusions = schedule.Exclusions;
        await dbContext.SaveChangesAsync(cancellationToken);

        return existingSchedule;
    }
}
