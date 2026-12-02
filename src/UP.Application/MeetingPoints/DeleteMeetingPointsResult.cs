namespace UP.Application.MeetingPoints;

public sealed record DeleteMeetingPointsResult(IReadOnlyList<Guid> MissingIds, IReadOnlyList<Guid> IdsInProducts);
