using UP.Domain.MvpSchedules;

namespace UP.Application.MvpSchedules;

public interface IMvpScheduleService
{
    Task<MvpSchedule?> GetAsync(Guid productId, CancellationToken cancellationToken);

    Task<MvpSchedule?> CreateOrUpdateAsync(MvpSchedule schedule, CancellationToken cancellationToken);
}
