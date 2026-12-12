using UP.Domain.Schedules;

namespace UP.Application.Products.Schedules;

public interface IScheduleService
{
    Task<Schedule?> GetAsync(Guid productId, CancellationToken cancellationToken);

    Task<Schedule?> CreateOrUpdateAsync(Schedule schedule, CancellationToken cancellationToken);

    Task<IReadOnlyList<ScheduledDeparture>?> GetDeparturesAsync(
        Guid productId,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken);
}
