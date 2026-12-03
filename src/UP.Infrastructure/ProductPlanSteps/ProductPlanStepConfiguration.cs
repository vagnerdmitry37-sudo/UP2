using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using UP.Domain.Products;

namespace UP.Infrastructure.ProductPlanSteps;

internal sealed class ProductPlanStepConfiguration : IEntityTypeConfiguration<ProductPlanStep>
{
    private const int IconMaxLength = 50;
    private const string TextColumnType = "hstore";

    public void Configure(EntityTypeBuilder<ProductPlanStep> builder)
    {
        builder.ToTable("ProductPlanSteps");

        builder.HasKey(step => step.Id);
        builder.Property(step => step.Id).ValueGeneratedNever();

        builder.Property(step => step.Icon)
            .HasMaxLength(IconMaxLength)
            .IsRequired();

        builder.Property(step => step.Title).HasColumnType(TextColumnType).IsRequired();
        builder.Property(step => step.Description).HasColumnType(TextColumnType).IsRequired();

        builder.HasIndex(step => step.ProductId);
    }
}
