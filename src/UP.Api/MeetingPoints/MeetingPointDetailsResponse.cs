using UP.Api.Images;

namespace UP.Api.MeetingPoints;

public sealed record MeetingPointDetailsResponse(
    Guid Id,
    Dictionary<string, string> Name,
    Dictionary<string, string> Description,
    string MapUrl,
    IReadOnlyList<ImageResponse> Images);
