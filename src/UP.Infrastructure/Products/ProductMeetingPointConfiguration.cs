using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using UP.Domain.Products;

namespace UP.Infrastructure.Products;

internal sealed class ProductMeetingPointConfiguration : IEntityTypeConfiguration<ProductMeetingPoint>
{
    public void Configure(EntityTypeBuilder<ProductMeetingPoint> builder)
    {
        builder.ToTable("ProductMeetingPoints");

        builder.HasKey(link => new { link.ProductId, link.MeetingPointId });

        builder.HasOne(link => link.MeetingPoint)
            .WithMany()
            .HasForeignKey(link => link.MeetingPointId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(link => link.MeetingPointId);
    }
}
