using UP.Application.Images;
using UP.Domain.MeetingPoints;

namespace UP.Application.MeetingPoints;

public sealed record MeetingPointDetails(MeetingPoint MeetingPoint, IReadOnlyList<PublicImage> Images);
