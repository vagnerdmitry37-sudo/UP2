namespace UP.Api.MeetingPoints;

public sealed record MeetingPointResponse(
    Guid Id,
    string Name,
    string MapUrl,
    string? ThumbnailUrl);
