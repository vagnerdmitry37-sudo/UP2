using UP.Domain.MeetingPoints;

namespace UP.Application.MeetingPoints;

public sealed record UpdateMeetingPointsResult(
    IReadOnlyList<MeetingPoint> Updated,
    IReadOnlyList<Guid> MissingIds,
    MeetingPointTranslationsError? TranslationsError);
