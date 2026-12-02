using System.ComponentModel.DataAnnotations;

using UP.Api.Translations;

namespace UP.Api.MeetingPoints;

public sealed record UpdateMeetingPointRequest(
    Guid Id,
    [Required, LocalizedText(200)] Dictionary<string, string> Name,
    [Required, LocalizedText(2000)] Dictionary<string, string> Description,
    [Required, Url, MaxLength(2000)] string MapUrl);
