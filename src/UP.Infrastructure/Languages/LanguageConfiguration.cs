using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using UP.Domain.Languages;

namespace UP.Infrastructure.Languages;

internal sealed class LanguageConfiguration : IEntityTypeConfiguration<Language>
{
    private const int CodeLength = 2;
    private const int NameMaxLength = 100;
    private const int NativeNameMaxLength = 100;

    public void Configure(EntityTypeBuilder<Language> builder)
    {
        builder.ToTable("Languages");

        builder.HasKey(language => language.Id);
        builder.Property(language => language.Id).ValueGeneratedNever();

        builder.Property(language => language.Code)
            .HasMaxLength(CodeLength)
            .IsRequired();

        builder.Property(language => language.Name)
            .HasMaxLength(NameMaxLength)
            .IsRequired();

        builder.Property(language => language.NativeName)
            .HasMaxLength(NativeNameMaxLength)
            .IsRequired();

        builder.HasIndex(language => language.Code).IsUnique();

        builder.HasIndex(language => language.IsDefault)
            .IsUnique()
            .HasFilter("\"IsDefault\"");
    }
}
