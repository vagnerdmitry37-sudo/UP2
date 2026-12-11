using UP.Domain.Schedules;

namespace UP.Application.Products.Schedules;

public interface IScheduleService
{
    Task<Schedule?> GetAsync(Guid productId, CancellationToken cancellationToken);

    Task<Schedule?> CreateOrUpdateAsync(Schedule schedule, CancellationToken cancellationToken);
}
