using Riok.Mapperly.Abstractions;

using UP.Api.Images;
using UP.Application.MeetingPoints;
using UP.Domain.MeetingPoints;
using UP.Domain.Translations;

namespace UP.Api.MeetingPoints;

[Mapper]
internal static partial class MeetingPointMapper
{
    [MapperIgnoreTarget(nameof(MeetingPoint.Id))]
    [MapperIgnoreTarget(nameof(MeetingPoint.CreatedAt))]
    [MapperIgnoreTarget(nameof(MeetingPoint.SortOrder))]
    public static partial MeetingPoint ToMeetingPoint(this CreateMeetingPointRequest request);

    [MapperIgnoreTarget(nameof(MeetingPoint.CreatedAt))]
    [MapperIgnoreTarget(nameof(MeetingPoint.SortOrder))]
    public static partial MeetingPoint ToMeetingPoint(this UpdateMeetingPointRequest request);

    public static MeetingPointDetailsResponse ToResponse(this MeetingPointDetails details) => new(
        details.MeetingPoint.Id,
        details.MeetingPoint.Name,
        details.MeetingPoint.Description,
        details.MeetingPoint.MapUrl,
        details.Images.ToResponses());

    public static IReadOnlyList<MeetingPointDetailsResponse> ToResponses(
        this IReadOnlyList<MeetingPointDetails> meetingPoints) =>
        [.. meetingPoints.Select(details => details.ToResponse())];

    public static MeetingPointsPageResponse ToResponse(this MeetingPointsPage page) => new(
        [.. page.Items.Select(meetingPoint => ToResponse(
            meetingPoint,
            page.DefaultLanguageCode,
            page.ThumbnailUrls.GetValueOrDefault(meetingPoint.Id)))],
        page.TotalRecords);

    private static MeetingPointResponse ToResponse(
        MeetingPoint meetingPoint,
        string languageCode,
        string? thumbnailUrl) => new(
        meetingPoint.Id,
        TranslatedTexts.InLanguage(meetingPoint.Name, languageCode),
        meetingPoint.MapUrl,
        thumbnailUrl);
}
