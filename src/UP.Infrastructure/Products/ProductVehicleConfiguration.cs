using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using UP.Domain.Products;

namespace UP.Infrastructure.Products;

internal sealed class ProductVehicleConfiguration : IEntityTypeConfiguration<ProductVehicle>
{
    public void Configure(EntityTypeBuilder<ProductVehicle> builder)
    {
        builder.ToTable("ProductVehicles");

        builder.HasKey(link => new { link.ProductId, link.VehicleId });

        builder.HasOne(link => link.Vehicle)
            .WithMany()
            .HasForeignKey(link => link.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(link => link.VehicleId);
    }
}
