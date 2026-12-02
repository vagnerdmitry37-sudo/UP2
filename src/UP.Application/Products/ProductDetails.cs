using UP.Application.Images;
using UP.Application.MeetingPoints;
using UP.Domain.Products;

namespace UP.Application.Products;

public sealed record ProductDetails(
    Product Product,
    IReadOnlyList<PublicImage> Images,
    IReadOnlyList<MeetingPointDetails> MeetingPoints);
