using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using UP.Domain.Settings;
using UP.Infrastructure.Identity;

namespace UP.Infrastructure.Settings;

internal sealed class UserSettingsConfiguration : IEntityTypeConfiguration<UserSettings>
{
    private const int ThemeMaxLength = 20;
    private const int InterfaceLanguageMaxLength = 20;

    public void Configure(EntityTypeBuilder<UserSettings> builder)
    {
        builder.ToTable("UserSettings");

        builder.HasKey(settings => settings.UserId);
        builder.Property(settings => settings.UserId).ValueGeneratedNever();

        builder.Property(settings => settings.Theme)
            .HasConversion<string>()
            .HasMaxLength(ThemeMaxLength)
            .IsRequired();

        builder.Property(settings => settings.InterfaceLanguage)
            .HasConversion<string>()
            .HasMaxLength(InterfaceLanguageMaxLength)
            .IsRequired();

        builder.HasOne<ApplicationUser>()
            .WithOne()
            .HasForeignKey<UserSettings>(settings => settings.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
