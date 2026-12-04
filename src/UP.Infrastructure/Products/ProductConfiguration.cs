using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using UP.Domain.Products;

namespace UP.Infrastructure.Products;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    private const int TypeMaxLength = 50;
    private const int StatusMaxLength = 50;
    private const string ExistingProductsStatusSql = "'Published'";
    private const string TextColumnType = "hstore";
    private const string EmptyTextSql = "''::hstore";
    private const string EveryDaySql =
        "ARRAY['Monday','Tuesday','Wednesday','Thursday','Friday','Saturday','Sunday']::text[]";

    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");

        builder.HasKey(product => product.Id);
        builder.Property(product => product.Id).ValueGeneratedNever();

        builder.Property(product => product.Type)
            .HasConversion<string>()
            .HasMaxLength(TypeMaxLength)
            .IsRequired();

        builder.HasDiscriminator(product => product.Type)
            .HasValue<GroupExcursion>(ProductType.GroupExcursion)
            .HasValue<IndividualExcursion>(ProductType.IndividualExcursion)
            .HasValue<IndividualTransfer>(ProductType.IndividualTransfer)
            .HasValue<GroupTransfer>(ProductType.GroupTransfer);

        builder.Property(product => product.Status)
            .HasConversion<string>()
            .HasMaxLength(StatusMaxLength)
            .HasDefaultValueSql(ExistingProductsStatusSql)
            .IsRequired();

        builder.PrimitiveCollection(product => product.AvailableDays)
            .HasDefaultValueSql(EveryDaySql)
            .IsRequired()
            .ElementType()
            .HasConversion<string>();

        builder.Property(product => product.Name).HasColumnType(TextColumnType).IsRequired();
        builder.Property(product => product.SeoDescription).HasColumnType(TextColumnType).IsRequired();
        builder.Property(product => product.ShortDescription).HasColumnType(TextColumnType).IsRequired();
        builder.Property(product => product.Description)
            .HasColumnType(TextColumnType)
            .HasDefaultValueSql(EmptyTextSql)
            .IsRequired();
        builder.Property(product => product.Included)
            .HasColumnType(TextColumnType)
            .HasDefaultValueSql(EmptyTextSql)
            .IsRequired();
        builder.Property(product => product.NotIncluded)
            .HasColumnType(TextColumnType)
            .HasDefaultValueSql(EmptyTextSql)
            .IsRequired();
        builder.Property(product => product.From)
            .HasColumnType(TextColumnType)
            .HasDefaultValueSql(EmptyTextSql)
            .IsRequired();
        builder.Property(product => product.To)
            .HasColumnType(TextColumnType)
            .HasDefaultValueSql(EmptyTextSql)
            .IsRequired();

        builder.HasMany(product => product.Prices)
            .WithOne()
            .HasForeignKey(price => price.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(product => product.MeetingPoints)
            .WithOne()
            .HasForeignKey(link => link.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(product => product.Vehicles)
            .WithOne()
            .HasForeignKey(link => link.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(product => product.PlanSteps)
            .WithOne()
            .HasForeignKey(step => step.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(product => product.Type);
        builder.HasIndex(product => product.Status);
    }
}
