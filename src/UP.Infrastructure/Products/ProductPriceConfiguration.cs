using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using UP.Domain.Products;

namespace UP.Infrastructure.Products;

internal sealed class ProductPriceConfiguration : IEntityTypeConfiguration<ProductPrice>
{
    private const int AmountPrecision = 18;
    private const int AmountScale = 2;

    public void Configure(EntityTypeBuilder<ProductPrice> builder)
    {
        builder.ToTable("ProductPrices");

        builder.HasKey(price => new { price.ProductId, price.CurrencyId });

        builder.Property(price => price.Amount)
            .HasPrecision(AmountPrecision, AmountScale);

        builder.Ignore(price => price.IsCalculated);

        builder.HasOne(price => price.Currency)
            .WithMany()
            .HasForeignKey(price => price.CurrencyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(price => price.CurrencyId);
    }
}
