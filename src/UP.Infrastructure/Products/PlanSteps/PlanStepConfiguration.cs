using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using UP.Domain.Products;

namespace UP.Infrastructure.Products.PlanSteps;

internal sealed class PlanStepConfiguration : IEntityTypeConfiguration<PlanStep>
{
    private const int IconMaxLength = 50;
    private const string TextColumnType = "hstore";

    public void Configure(EntityTypeBuilder<PlanStep> builder)
    {
        builder.ToTable("PlanSteps");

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
