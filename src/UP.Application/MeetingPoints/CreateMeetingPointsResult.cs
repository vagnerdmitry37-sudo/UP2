using UP.Domain.MeetingPoints;

namespace UP.Application.MeetingPoints;

public sealed record CreateMeetingPointsResult(
    IReadOnlyList<MeetingPoint> Created,
    MeetingPointTranslationsError? TranslationsError);
