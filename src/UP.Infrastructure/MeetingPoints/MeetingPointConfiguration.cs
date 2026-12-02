using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using UP.Domain.MeetingPoints;

namespace UP.Infrastructure.MeetingPoints;

internal sealed class MeetingPointConfiguration : IEntityTypeConfiguration<MeetingPoint>
{
    private const string TextColumnType = "hstore";
    private const int MapUrlMaxLength = 2000;

    public void Configure(EntityTypeBuilder<MeetingPoint> builder)
    {
        builder.ToTable("MeetingPoints");

        builder.HasKey(meetingPoint => meetingPoint.Id);
        builder.Property(meetingPoint => meetingPoint.Id).ValueGeneratedNever();

        builder.Property(meetingPoint => meetingPoint.Name).HasColumnType(TextColumnType).IsRequired();
        builder.Property(meetingPoint => meetingPoint.Description).HasColumnType(TextColumnType).IsRequired();

        builder.Property(meetingPoint => meetingPoint.MapUrl).HasMaxLength(MapUrlMaxLength).IsRequired();
    }
}
