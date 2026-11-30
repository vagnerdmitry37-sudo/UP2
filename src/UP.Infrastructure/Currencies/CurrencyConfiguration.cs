using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using UP.Domain.Currencies;

namespace UP.Infrastructure.Currencies;

internal sealed class CurrencyConfiguration : IEntityTypeConfiguration<Currency>
{
    private const int CodeLength = 3;
    private const int NameMaxLength = 100;
    private const int SymbolMaxLength = 5;
    private const int RatePrecision = 18;
    private const int RateScale = 6;

    public void Configure(EntityTypeBuilder<Currency> builder)
    {
        builder.ToTable("Currencies");

        builder.HasKey(currency => currency.Id);
        builder.Property(currency => currency.Id).ValueGeneratedNever();

        builder.Property(currency => currency.Code)
            .HasMaxLength(CodeLength)
            .IsRequired();

        builder.Property(currency => currency.Name)
            .HasMaxLength(NameMaxLength)
            .IsRequired();

        builder.Property(currency => currency.Symbol)
            .HasMaxLength(SymbolMaxLength)
            .IsRequired();

        builder.Property(currency => currency.Rate)
            .HasPrecision(RatePrecision, RateScale)
            .HasDefaultValue(1m);

        builder.HasIndex(currency => currency.Code).IsUnique();

        builder.HasIndex(currency => currency.IsBase)
            .IsUnique()
            .HasFilter("\"IsBase\"");
    }
}
