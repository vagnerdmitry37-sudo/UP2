using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using UP.Domain.MvpSchedules;
using UP.Domain.Products;

namespace UP.Infrastructure.MvpSchedules;

internal sealed class MvpScheduleConfiguration : IEntityTypeConfiguration<MvpSchedule>
{
    private const int AvailabilityMaxLength = 50;

    public void Configure(EntityTypeBuilder<MvpSchedule> builder)
    {
        builder.ToTable("MvpSchedules");

        builder.HasKey(schedule => schedule.Id);
        builder.Property(schedule => schedule.Id).ValueGeneratedNever();

        builder.Property(schedule => schedule.Availability)
            .HasConversion<string>()
            .HasMaxLength(AvailabilityMaxLength)
            .IsRequired();

        builder.OwnsMany(schedule => schedule.WeekdayDepartures, departure =>
        {
            departure.ToJson();
            departure.Property(item => item.Day).HasConversion<string>();
        });
        builder.OwnsMany(schedule => schedule.DateDepartures, departure => departure.ToJson());
        builder.OwnsMany(schedule => schedule.Overrides, scheduleOverride => scheduleOverride.ToJson());

        builder.HasOne<Product>()
            .WithOne(product => product.MvpSchedule)
            .HasForeignKey<MvpSchedule>(schedule => schedule.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
