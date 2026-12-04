using UP.Domain.MeetingPoints;

namespace UP.Application.MeetingPoints;

public sealed record MeetingPointsPage(
    IReadOnlyList<MeetingPoint> Items,
    int TotalRecords,
    string DefaultLanguageCode,
    IReadOnlyDictionary<Guid, string> ThumbnailUrls);
