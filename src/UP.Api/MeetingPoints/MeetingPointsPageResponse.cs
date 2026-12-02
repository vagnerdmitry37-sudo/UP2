namespace UP.Api.MeetingPoints;

public sealed record MeetingPointsPageResponse(IReadOnlyList<MeetingPointResponse> Items, int TotalRecords);
