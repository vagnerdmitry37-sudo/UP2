using UP.Domain.MeetingPoints;

namespace UP.Application.MeetingPoints;

public interface IMeetingPointService
{
    Task<CreateMeetingPointsResult> CreateAsync(
        IReadOnlyList<MeetingPoint> meetingPoints,
        CancellationToken cancellationToken);

    Task<MeetingPointsPage> GetAllAsync(
        int first,
        int rows,
        string? globalFilter,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<MeetingPointDetails>> GetByIdsAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken);

    Task<UpdateMeetingPointsResult> UpdateAsync(
        IReadOnlyList<MeetingPoint> meetingPoints,
        CancellationToken cancellationToken);

    Task<DeleteMeetingPointsResult> DeleteAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken);

    Task<bool> MoveAsync(Guid id, Guid targetId, CancellationToken cancellationToken);
}
