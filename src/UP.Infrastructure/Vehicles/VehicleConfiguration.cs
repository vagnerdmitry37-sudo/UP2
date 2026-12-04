using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using UP.Domain.Vehicles;

namespace UP.Infrastructure.Vehicles;

internal sealed class VehicleConfiguration : IEntityTypeConfiguration<Vehicle>
{
    private const string TextColumnType = "hstore";

    public void Configure(EntityTypeBuilder<Vehicle> builder)
    {
        builder.ToTable("Vehicles");

        builder.HasKey(vehicle => vehicle.Id);
        builder.Property(vehicle => vehicle.Id).ValueGeneratedNever();

        builder.Property(vehicle => vehicle.Name).HasColumnType(TextColumnType).IsRequired();
        builder.Property(vehicle => vehicle.Description).HasColumnType(TextColumnType).IsRequired();
    }
}
