using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using UP.Domain.Products;

namespace UP.Infrastructure.Products;

internal sealed class ProductTranslationConfiguration : IEntityTypeConfiguration<ProductTranslation>
{
    private const int NameMaxLength = 200;
    private const int SeoDescriptionMaxLength = 160;
    private const int ShortDescriptionMaxLength = 200;
    private const int RouteLocationMaxLength = 200;

    public void Configure(EntityTypeBuilder<ProductTranslation> builder)
    {
        builder.ToTable("ProductTranslations");

        builder.HasKey(translation => new { translation.ProductId, translation.LanguageId });

        builder.Property(translation => translation.Name)
            .HasMaxLength(NameMaxLength)
            .IsRequired();

        builder.Property(translation => translation.SeoDescription)
            .HasMaxLength(SeoDescriptionMaxLength)
            .IsRequired();

        builder.Property(translation => translation.ShortDescription)
            .HasMaxLength(ShortDescriptionMaxLength)
            .IsRequired();

        builder.OwnsOne(translation => translation.Route, route =>
        {
            route.Property(location => location.From).HasMaxLength(RouteLocationMaxLength).IsRequired();
            route.Property(location => location.To).HasMaxLength(RouteLocationMaxLength).IsRequired();
        });

        builder.HasOne(translation => translation.Language)
            .WithMany()
            .HasForeignKey(translation => translation.LanguageId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(translation => translation.LanguageId);
    }
}
