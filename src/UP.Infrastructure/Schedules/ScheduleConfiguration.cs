using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using UP.Domain.Products;
using UP.Domain.Schedules;

namespace UP.Infrastructure.Schedules;

internal sealed class ScheduleConfiguration : IEntityTypeConfiguration<Schedule>
{
    private const int AvailabilityMaxLength = 50;

    public void Configure(EntityTypeBuilder<Schedule> builder)
    {
        builder.ToTable("Schedules");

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
            .WithOne(product => product.Schedule)
            .HasForeignKey<Schedule>(schedule => schedule.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
