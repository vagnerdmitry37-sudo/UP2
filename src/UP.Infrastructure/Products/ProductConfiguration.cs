using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using UP.Domain.Products;

namespace UP.Infrastructure.Products;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    private const int TypeMaxLength = 50;
    private const int NameMaxLength = 200;
    private const int SeoDescriptionMaxLength = 160;
    private const int ShortDescriptionMaxLength = 200;
    private const int RouteLocationMaxLength = 200;

    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");

        builder.HasKey(product => product.Id);
        builder.Property(product => product.Id).ValueGeneratedNever();

        builder.Property(product => product.Type)
            .HasConversion<string>()
            .HasMaxLength(TypeMaxLength)
            .IsRequired();

        builder.Property(product => product.Name)
            .HasMaxLength(NameMaxLength)
            .IsRequired();

        builder.Property(product => product.SeoDescription)
            .HasMaxLength(SeoDescriptionMaxLength)
            .IsRequired();

        builder.Property(product => product.ShortDescription)
            .HasMaxLength(ShortDescriptionMaxLength)
            .IsRequired();

        builder.OwnsOne(product => product.Route, route =>
        {
            route.Property(location => location.From).HasMaxLength(RouteLocationMaxLength).IsRequired();
            route.Property(location => location.To).HasMaxLength(RouteLocationMaxLength).IsRequired();
        });

        builder.HasMany(product => product.Prices)
            .WithOne()
            .HasForeignKey(price => price.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(product => product.Translations)
            .WithOne()
            .HasForeignKey(translation => translation.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(product => product.Type);
    }
}
